using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public sealed record ImmediateSessionRequired;
public sealed class SessionRevocationOptions
{
    public bool Enabled { get; set; } // No normal endpoint is opted in by this proposal.
    public int DeadlineMilliseconds { get; set; } = 2000;
}
public readonly record struct VerifiedSession(Guid Subject, Guid SessionId, DateTimeOffset Expires);
public interface ISessionAuthority
{
    Task<bool> ActiveAsync(VerifiedSession session, CancellationToken cancellationToken);
}

// Uses the existing datasource/pool only. No Auth table grant or token storage.
internal sealed class PostgresSessionAuthority(ConflumixDatabase database) : ISessionAuthority
{
    public async Task<bool> ActiveAsync(VerifiedSession session, CancellationToken cancellationToken)
    {
        if (database.DataSource is null) throw new InvalidOperationException("Session authority unavailable");
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT private_session_guard.active_session(@subject,@session,@expires)", connection) { CommandTimeout = 2 };
        command.Parameters.AddWithValue("subject", session.Subject);
        command.Parameters.AddWithValue("session", session.SessionId);
        command.Parameters.Add("expires", NpgsqlDbType.TimestampTz).Value = session.Expires.UtcDateTime;
        return await command.ExecuteScalarAsync(cancellationToken) is true;
    }
}

/// <summary>After JWT authentication/authorization; fresh authority on each opted-in request.
/// No cross-request positive cache, no caller-supplied identity, no mutation retries.
/// Requests admitted before a revocation commits may finish; see Configuration07.
/// </summary>
public sealed class ImmediateSessionRevocationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ISessionAuthority authority,
        IOptions<SessionRevocationOptions> options, TimeProvider clock)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint?.Metadata.GetMetadata<ImmediateSessionRequired>() is null ||
            endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        { await next(context); return; }

        context.Response.Headers.CacheControl = "private,no-store";
        context.Response.Headers.Pragma = "no-cache";
        if (context.User.Identity?.IsAuthenticated != true || !TrySession(context.User, clock.GetUtcNow(), out var session))
        { context.Response.StatusCode = StatusCodes.Status401Unauthorized; return; }
        // A marked endpoint cannot silently run unprotected if deployment is incomplete.
        if (!options.Value.Enabled || options.Value.DeadlineMilliseconds is < 10 or > 2000)
        { await Unavailable(context); return; }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        deadline.CancelAfter(options.Value.DeadlineMilliseconds);
        bool active;
        try
        {
            // WaitAsync bounds even an incorrectly implemented dependency that ignores cancellation.
            active = await authority.ActiveAsync(session, deadline.Token).WaitAsync(deadline.Token);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { throw; }
        catch (Exception) { await Unavailable(context); return; }
        if (!active || session.Expires <= clock.GetUtcNow())
        { context.Response.StatusCode = StatusCodes.Status401Unauthorized; return; }
        await next(context);
    }

    public static bool TrySession(ClaimsPrincipal principal, DateTimeOffset now, out VerifiedSession session)
    {
        session = default;
        // Duplicate authority claims are ambiguous even when the JWT is signed.
        string? One(string name) { var values=principal.FindAll(name).ToArray(); return values.Length==1?values[0].Value:null; }
        if (!Guid.TryParseExact(One("sub"), "D", out var subject) || subject == Guid.Empty ||
            !Guid.TryParseExact(One("session_id"), "D", out var id) || id == Guid.Empty ||
            !long.TryParse(One("exp"), NumberStyles.None, CultureInfo.InvariantCulture, out var exp)) return false;
        DateTimeOffset expires;
        try { expires=DateTimeOffset.FromUnixTimeSeconds(exp); } catch (ArgumentOutOfRangeException) { return false; }
        if (expires<=now) return false;
        session=new(subject,id,expires); return true;
    }
    private static async Task Unavailable(HttpContext context)
    {
        context.Response.Headers.RetryAfter="2";
        await Results.Problem(statusCode:503,title:"Session verification unavailable").ExecuteAsync(context);
    }
}
