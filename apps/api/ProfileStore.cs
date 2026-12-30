using System.Security.Claims;
using System.Text.Json;
using Npgsql;

namespace Conflumix.Api;

public sealed record AuthProfile(
    Guid AccountId,
    Guid AuthUserId,
    string Email,
    string Status,
    string FullName,
    string DisplayName,
    SellerAccess SellerAccess);

public sealed record SellerAccess(
    bool HasSellerProfile,
    bool HasActiveParticipation,
    bool HasStore,
    bool HasSubmittedDocuments,
    string? IdentityStatus,
    string? PrimaryMode)
{
    // A profile or a marketplace selection is not seller authorization. New
    // sellers become eligible only after the backend has persisted a complete
    // profile, active marketplace participation, a store, and both documents.
    // pending_review remains accepted only as a compatibility state for sellers
    // created before automatic activation replaced mandatory manual approval.
    public bool HasSellerWorkspace => HasSellerProfile && HasActiveParticipation && HasStore &&
        HasSubmittedDocuments &&
        IdentityStatus is "profile_complete" or "pending_review" or "accepted";

    public string ActivationStatus => HasSellerWorkspace ? "active" : "incomplete";

    // This removes identity review as an ordinary-seller publication gate.
    // Listing/category validation remains independently required at publication.
    public bool CanPublishProducts => HasSellerWorkspace && PrimaryMode == "trove";
}

public sealed class ProfileStore(NpgsqlDataSource? dataSource)
{
    public async Task<AuthProfile?> EnsureAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        if (dataSource is null)
        {
            throw new InvalidOperationException("The database connection is not configured.");
        }

        if (ReadAuthUserId(user) is not Guid authUserId)
        {
            return null;
        }

        var email = ReadEmail(user);
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        email = email.Trim();
        var name = ReadName(user);
        var fullName = Normalize(name, 120);
        var displayName = Normalize(name, 80);

        await using var connection = await dataSource.OpenObservedConnectionAsync(cancellationToken);
        // Existing initialized accounts need one atomic statement, rather than
        // holding their account-row lock across several network round trips.
        var initialized = await ReadInitializedAccountAsync(connection, authUserId, email, cancellationToken);
        if (initialized is not null) return initialized;
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var account = await ResolveAccountAsync(connection, transaction, authUserId, email, cancellationToken);
            if (account is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return null;
            }

            if (account.AuthUserId is not Guid resolvedAuthUserId || resolvedAuthUserId != authUserId)
            {
                throw new InvalidOperationException(
                    "The resolved account is not linked to the authenticated identity.");
            }

            await EnsureProfileRowsAsync(connection, transaction, account.AccountId, fullName, displayName, cancellationToken);
            var profile = await ReadProfileAsync(connection, transaction, account.AccountId, cancellationToken);
            var sellerAccess = await ReadSellerAccessAsync(connection, transaction, account.AccountId, cancellationToken);
            if (account.Status is "suspended" or "deleted")
                sellerAccess = sellerAccess with { HasActiveParticipation = false };
            await transaction.CommitAsync(cancellationToken);

            return new AuthProfile(
                account.AccountId,
                resolvedAuthUserId,
                account.Email,
                account.Status,
                profile.FullName,
                profile.DisplayName,
                sellerAccess);
        }
        catch
        {
            // Broken/cancelled connections can already have disposed their transaction.
            // Cleanup must not replace the original database error with ObjectDisposedException.
            try { await transaction.RollbackAsync(CancellationToken.None); }
            catch (Exception cleanup) when (cleanup is NpgsqlException or InvalidOperationException or OperationCanceledException) { }
            throw;
        }
    }

    internal static string InitializedAccountSql => """
        WITH account AS (
          UPDATE app.app_user u SET email=@email,
            status=CASE WHEN u.status='pending' THEN 'active' ELSE u.status END,
            last_seen_at=now(),updated_at=now()
          WHERE u.auth_user_id=@auth_user_id
            AND EXISTS(SELECT 1 FROM app.user_profile p WHERE p.user_id=u.id)
            AND EXISTS(SELECT 1 FROM app.user_setting s WHERE s.user_id=u.id)
          RETURNING u.id,u.auth_user_id,u.email,u.status
        )
        SELECT account.id,account.auth_user_id,account.email,account.status,
          profile.full_name,profile.display_name,seller_access.*
        FROM account JOIN app.user_profile profile ON profile.user_id=account.id
        CROSS JOIN LATERAL (
        """ + SellerAccessSql.Trim().TrimEnd(';').Replace("@user_id","account.id",StringComparison.Ordinal) + "\n) seller_access";

    private static async Task<AuthProfile?> ReadInitializedAccountAsync(NpgsqlConnection connection,
        Guid authUserId,string email,CancellationToken ct)
    {
        await using var command=new NpgsqlCommand(InitializedAccountSql,connection);
        command.Parameters.AddWithValue("auth_user_id",authUserId);
        command.Parameters.AddWithValue("email",email);
        await using var reader=await command.ExecuteReaderAsync(ct);
        if(!await reader.ReadAsync(ct))return null;
        var status=reader.GetString(3);
        var access=new SellerAccess(reader.GetBoolean(6),reader.GetBoolean(7),reader.GetBoolean(8),reader.GetBoolean(9),
            reader.IsDBNull(10)?null:reader.GetString(10),reader.IsDBNull(11)?null:reader.GetString(11));
        if(status is "suspended" or "deleted")access=access with {HasActiveParticipation=false};
        return new AuthProfile(reader.GetGuid(0),reader.GetGuid(1),reader.GetString(2),status,
            reader.IsDBNull(4)?"CONFLUMIX user":reader.GetString(4),reader.IsDBNull(5)?"CONFLUMIX user":reader.GetString(5),access);
    }

    private static async Task<AccountRow?> ResolveAccountAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid authUserId,
        string email,
        CancellationToken cancellationToken)
    {
        var existing = await FindByAuthUserIdAsync(connection, transaction, authUserId, cancellationToken);
        if (existing is not null)
        {
            return await TouchAccountAsync(connection, transaction, existing.AccountId, email, cancellationToken);
        }

        var byEmail = await FindByEmailAsync(connection, transaction, email, cancellationToken);
        if (byEmail is not null)
        {
            if (byEmail.AuthUserId is null)
            {
                return await AttachAuthUserAsync(connection, transaction, byEmail.AccountId, authUserId, email, cancellationToken);
            }

            if (byEmail.AuthUserId == authUserId)
            {
                return await TouchAccountAsync(connection, transaction, byEmail.AccountId, email, cancellationToken);
            }

            throw new InvalidOperationException(
                "An existing account uses this email address but is linked to a different authentication identity.");
        }

        return await InsertAccountAsync(connection, transaction, authUserId, email, cancellationToken);
    }

    private static async Task<AccountRow?> FindByAuthUserIdAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid authUserId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT id, auth_user_id, email, status
            FROM app.app_user
            WHERE auth_user_id = @auth_user_id
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("auth_user_id", authUserId);
        return await ReadAccountAsync(command, cancellationToken);
    }

    private static async Task<AccountRow?> FindByEmailAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string email,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT id, auth_user_id, email, status
            FROM app.app_user
            WHERE lower(email) = lower(@email)
            ORDER BY (auth_user_id IS NOT NULL) DESC, updated_at DESC, created_at DESC
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("email", email);
        return await ReadAccountAsync(command, cancellationToken);
    }

    private static async Task<AccountRow?> InsertAccountAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid authUserId,
        string email,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO app.app_user (auth_user_id, email, status, last_seen_at)
            VALUES (@auth_user_id, @email, 'active', now())
            ON CONFLICT (auth_user_id) WHERE auth_user_id IS NOT NULL DO UPDATE
            SET email = EXCLUDED.email,
                last_seen_at = now(),
                updated_at = now()
            RETURNING id, auth_user_id, email, status;
            """;
        command.Parameters.AddWithValue("auth_user_id", authUserId);
        command.Parameters.AddWithValue("email", email);
        return await ReadAccountAsync(command, cancellationToken);
    }

    private static async Task<AccountRow?> AttachAuthUserAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid accountId,
        Guid authUserId,
        string email,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE app.app_user
            SET auth_user_id = @auth_user_id,
                email = @email,
                status = CASE WHEN status = 'pending' THEN 'active' ELSE status END,
                last_seen_at = now(),
                updated_at = now()
            WHERE id = @id
              AND (auth_user_id IS NULL OR auth_user_id = @auth_user_id)
            RETURNING id, auth_user_id, email, status;
            """;
        command.Parameters.AddWithValue("id", accountId);
        command.Parameters.AddWithValue("auth_user_id", authUserId);
        command.Parameters.AddWithValue("email", email);
        return await ReadAccountAsync(command, cancellationToken);
    }

    private static async Task<AccountRow?> TouchAccountAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid accountId,
        string email,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE app.app_user
            SET email = @email,
                status = CASE WHEN status = 'pending' THEN 'active' ELSE status END,
                last_seen_at = now(),
                updated_at = now()
            WHERE id = @id
            RETURNING id, auth_user_id, email, status;
            """;
        command.Parameters.AddWithValue("id", accountId);
        command.Parameters.AddWithValue("email", email);
        return await ReadAccountAsync(command, cancellationToken);
    }

    private static async Task EnsureProfileRowsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid accountId,
        string fullName,
        string displayName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO app.user_profile (user_id, full_name, display_name)
            VALUES (@user_id, @full_name, @display_name)
            ON CONFLICT (user_id) DO NOTHING;
            INSERT INTO app.user_setting (user_id)
            VALUES (@user_id)
            ON CONFLICT (user_id) DO NOTHING;
            """;
        command.Parameters.AddWithValue("user_id", accountId);
        command.Parameters.AddWithValue("full_name", fullName);
        command.Parameters.AddWithValue("display_name", displayName);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<(string FullName, string DisplayName)> ReadProfileAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT full_name, display_name
            FROM app.user_profile
            WHERE user_id = @user_id
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("user_id", accountId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (await reader.ReadAsync(cancellationToken))
        {
            var fullName = reader.IsDBNull(0) ? "CONFLUMIX user" : reader.GetString(0);
            var displayName = reader.IsDBNull(1) ? "CONFLUMIX user" : reader.GetString(1);
            return (fullName, displayName);
        }

        return ("CONFLUMIX user", "CONFLUMIX user");
    }

    internal const string SellerAccessSql = """
            SELECT
                EXISTS (
                    SELECT 1
                    FROM app.seller_profile AS seller
                    WHERE seller.user_id = @user_id
                ),
                EXISTS (
                    SELECT 1
                    FROM app.seller_profile AS seller
                    JOIN app.seller_participation AS participation
                      ON participation.seller_profile_id = seller.id
                    WHERE seller.user_id = @user_id
                      AND participation.mode IN ('trove', 'reuse')
                      AND participation.status = 'active'
                ),
                EXISTS (
                    SELECT 1
                    FROM app.seller_profile AS seller
                    JOIN app.store AS store
                      ON store.seller_profile_id = seller.id
                    JOIN app.seller_participation AS participation
                      ON participation.seller_profile_id = seller.id
                     AND participation.mode = store.mode
                     AND participation.status = 'active'
                    WHERE seller.user_id = @user_id
                      AND store.mode IN ('trove', 'reuse')
                      AND store.status IN ('draft', 'active')
                ),
                EXISTS (
                    SELECT 1
                    FROM app.verification_request AS request
                    JOIN app.verification_document AS document
                      ON document.verification_request_id = request.id
                    JOIN app.uploaded_asset AS asset ON asset.id = document.asset_id
                    WHERE request.subject_user_id = @user_id
                      AND request.verification_type = 'seller_identity'
                      AND request.status IN ('pending', 'under_review', 'approved')
                      AND asset.owner_user_id = @user_id
                      AND asset.purpose = 'verification_document'
                      AND asset.visibility = 'private'
                      AND asset.deleted_at IS NULL
                    GROUP BY request.id
                    HAVING count(DISTINCT document.document_type)
                           FILTER (WHERE document.document_type IN ('cnic_front', 'cnic_back')) = 2
                ),
                (SELECT seller.identity_status
                 FROM app.seller_profile AS seller
                 WHERE seller.user_id = @user_id
                 LIMIT 1),
                (SELECT participation.mode
                 FROM app.seller_profile AS seller
                 JOIN app.seller_participation AS participation ON participation.seller_profile_id = seller.id
                 JOIN app.store AS store ON store.seller_profile_id = seller.id AND store.mode = participation.mode
                 WHERE seller.user_id = @user_id AND participation.status = 'active'
                   AND store.status IN ('draft', 'active')
                 ORDER BY CASE participation.mode WHEN 'trove' THEN 0 ELSE 1 END LIMIT 1);
            """;

    private static async Task<SellerAccess> ReadSellerAccessAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = SellerAccessSql;
        command.Parameters.AddWithValue("user_id", accountId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return new SellerAccess(false, false, false, false, null, null);
        }

        return new SellerAccess(reader.GetBoolean(0), reader.GetBoolean(1), reader.GetBoolean(2),
            reader.GetBoolean(3), reader.IsDBNull(4) ? null : reader.GetString(4),
            reader.IsDBNull(5) ? null : reader.GetString(5));
    }

    private static async Task<AccountRow?> ReadAccountAsync(NpgsqlCommand command, CancellationToken cancellationToken)
    {
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var accountId = reader.GetGuid(0);
        var authUserId = reader.IsDBNull(1) ? (Guid?)null : reader.GetGuid(1);
        var email = reader.GetString(2);
        var status = reader.GetString(3);
        return new AccountRow(accountId, authUserId, email, status);
    }

    private static Guid? ReadAuthUserId(ClaimsPrincipal user)
    {
        var subject = user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(subject, out var authUserId) ? authUserId : null;
    }

    private static string? ReadEmail(ClaimsPrincipal user)
    {
        return user.FindFirstValue("email")
            ?? user.FindFirstValue(ClaimTypes.Email)
            ?? user.FindFirstValue("preferred_username");
    }

    private static string ReadName(ClaimsPrincipal user)
    {
        var metadataName = ReadNameFromMetadata(user);
        if (!string.IsNullOrWhiteSpace(metadataName))
        {
            return metadataName;
        }

        var directName = user.FindFirstValue("name")
            ?? user.FindFirstValue("full_name")
            ?? user.FindFirstValue(ClaimTypes.Name);
        if (!string.IsNullOrWhiteSpace(directName))
        {
            return directName;
        }

        var email = ReadEmail(user);
        return string.IsNullOrWhiteSpace(email) ? "CONFLUMIX user" : email.Split('@')[0];
    }

    private static string Normalize(string value, int maxLength)
    {
        var normalized = value.Trim();
        if (normalized.Length == 0)
        {
            return "CONFLUMIX user";
        }

        return normalized.Length <= maxLength ? normalized : normalized[..maxLength];
    }

    private static string? ReadNameFromMetadata(ClaimsPrincipal user)
    {
        foreach (var claim in user.FindAll("user_metadata"))
        {
            var value = claim.Value;
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            var trimmed = value.TrimStart();
            if (trimmed.StartsWith('{'))
            {
                try
                {
                    using var document = JsonDocument.Parse(value);
                    if (document.RootElement.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var key in new[] { "full_name", "name", "preferred_username" })
                        {
                            if (document.RootElement.TryGetProperty(key, out var property) &&
                                property.ValueKind == JsonValueKind.String)
                            {
                                var name = property.GetString();
                                if (!string.IsNullOrWhiteSpace(name))
                                {
                                    return name;
                                }
                            }
                        }
                    }
                }
                catch (JsonException)
                {
                    // Ignore malformed metadata claim and continue with other name sources.
                }
            }
        }

        return null;
    }

    private sealed record AccountRow(Guid AccountId, Guid? AuthUserId, string Email, string Status);
}
