using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Npgsql;

namespace Conflumix.Api;

public static class AuthEndpoints
{
    private const string LoggerCategory = "Conflumix.Api.AuthEndpoints";

    public static RouteHandlerBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        return app.MapGet("/api/auth/me", async (
            ClaimsPrincipal user,
            ProfileStore profiles,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            var logger = loggerFactory.CreateLogger(LoggerCategory);
            try
            {
                var profile = await profiles.EnsureAsync(user, cancellationToken);
                if (profile is null)
                {
                    return Results.Unauthorized();
                }

                return Results.Ok(new
                {
                    accountId = profile.AccountId,
                    authUserId = profile.AuthUserId,
                    email = profile.Email,
                    status = profile.Status,
                    fullName = profile.FullName,
                    displayName = profile.DisplayName,
                    sellerAccess = new
                    {
                        hasSellerProfile = profile.SellerAccess.HasSellerProfile,
                        hasActiveParticipation = profile.SellerAccess.HasActiveParticipation,
                        hasStore = profile.SellerAccess.HasStore,
                        hasSubmittedDocuments = profile.SellerAccess.HasSubmittedDocuments,
                        hasSellerWorkspace = profile.SellerAccess.HasSellerWorkspace,
                        activationStatus = profile.SellerAccess.ActivationStatus,
                        identityStatus = profile.SellerAccess.IdentityStatus,
                        primaryMode = profile.SellerAccess.PrimaryMode,
                        canPublishProducts = profile.SellerAccess.CanPublishProducts,
                    },
                });
            }
            catch (InvalidOperationException error) when (IsConfigurationError(error))
            {
                logger.LogError("Profile synchronization configuration unavailable; category {Category}.",error.GetType().Name);
                return Results.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "Profile service unavailable",
                    detail: "The profile service is not configured.",
                    extensions: new Dictionary<string, object?> { ["errorCode"] = "profile_service_not_configured" });
            }
            catch (InvalidOperationException error)
            {
                logger.LogWarning("Profile synchronization rejected the identity; category {Category}.",error.GetType().Name);
                return Results.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Profile synchronization conflict",
                    detail: "This account could not be synchronized safely. Contact support if the problem persists.",
                    extensions: new Dictionary<string, object?> { ["errorCode"] = "profile_sync_conflict" });
            }
            catch (PostgresException error)
            {
                logger.LogError(
                    "Profile lookup failed with PostgreSQL SQLSTATE {SqlState}.",
                    error.SqlState);
                return Results.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "Profile service unavailable",
                    detail: "The profile service is temporarily unavailable.",
                    extensions: new Dictionary<string, object?> { ["errorCode"] = "database_operation_failed" });
            }
            catch (NpgsqlException error)
            {
                logger.LogError("Profile database unavailable; category {Category}.",error.GetType().Name);
                return Results.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "Profile service unavailable",
                    detail: "The profile service is temporarily unavailable.",
                    extensions: new Dictionary<string, object?> { ["errorCode"] = "database_unavailable" });
            }
            catch (Exception error)
            {
                logger.LogError("Profile synchronization failed; category {Category}.",error.GetType().Name);
                return Results.Problem(
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "Profile synchronization failed",
                    detail: "The profile service could not complete account synchronization.",
                    extensions: new Dictionary<string, object?> { ["errorCode"] = "profile_sync_failed" });
            }
        }).RequireAuthorization();
    }

    public static RouteHandlerBuilder MapDatabaseHealth(this IEndpointRouteBuilder app)
    {
        return app.MapGet("/health/db", async (
            ConflumixDatabase database,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            var logger = loggerFactory.CreateLogger(LoggerCategory);
            var dataSource = database.DataSource;
            if (dataSource is null)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "Database unavailable",
                    detail: "The database connection is not configured.",
                    extensions: new Dictionary<string, object?> { ["errorCode"] = "database_not_configured" });
            }

            try
            {
                await using var connection = await dataSource.OpenObservedConnectionAsync(cancellationToken);
                await using var command = connection.CreateCommand();
                command.CommandText = "SELECT 1";
                var result = await command.ExecuteScalarAsync(cancellationToken);
                return Results.Ok(new { status = "ok", database = result is not null });
            }
            catch (NpgsqlException error)
            {
                logger.LogError("Database health check failed; category {Category}.",error.GetType().Name);
                return Results.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "Database unavailable",
                    detail: "The database connection could not be established.");
            }
        });
    }

    private static bool IsConfigurationError(InvalidOperationException error)
    {
        return error.Message.Contains("database connection is not configured", StringComparison.OrdinalIgnoreCase);
    }
}
