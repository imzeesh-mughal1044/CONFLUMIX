using System.Data;
using System.Data.Common;
using System.Security.Claims;

namespace Conflumix.Api;

/// <summary>Unrouted RLS pilot integration. The caller supplies an unopened lease
/// from the existing restricted datasource, never a privileged/new identity pool.
/// All commands and transaction-local identity share this one transaction.
/// This is not a generic replacement for public/worker/fulfillment transactions.
/// </summary>
public static class DatabaseActorTransaction
{
    public static async Task<T> RunAsync<T>(DbConnection connection, ClaimsPrincipal verifiedPrincipal,
        Func<DbConnection,DbTransaction,Guid,CancellationToken,Task<T>> operation, CancellationToken ct)
    {
        var subjects=verifiedPrincipal.FindAll("sub").ToArray();
        if (verifiedPrincipal.Identity?.IsAuthenticated!=true || subjects.Length!=1 ||
            !Guid.TryParseExact(subjects[0].Value,"D",out var subject) || subject==Guid.Empty)
            throw new UnauthorizedAccessException("Verified subject required");
        if (connection.State!=ConnectionState.Closed) throw new InvalidOperationException("Unopened dedicated lease required");
        try
        {
            await connection.OpenAsync(ct);
            await using var tx=await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted,ct);
            try
            {
                await using var resolve=connection.CreateCommand();resolve.Transaction=tx;
                resolve.CommandText="SELECT id FROM app.app_user WHERE auth_user_id=@subject AND status='active'";
                Add(resolve,"subject",subject);
                if (await resolve.ExecuteScalarAsync(ct) is not Guid actor) throw new UnauthorizedAccessException("Active account required");
                await using var context=connection.CreateCommand();context.Transaction=tx;
                context.CommandText="SELECT set_config('conflumix.actor_id',@actor,true)";
                Add(context,"actor",actor.ToString("D"));
                await context.ExecuteScalarAsync(ct);
                var result=await operation(connection,tx,actor,ct);
                ct.ThrowIfCancellationRequested();await tx.CommitAsync(ct);return result;
            }
            catch
            {
                // Close/dispose still runs if rollback itself fails. Preserve the
                // original failure rather than replacing it with cleanup detail.
                try { await tx.RollbackAsync(CancellationToken.None); } catch { }
                throw;
            }
        }
        finally { await connection.CloseAsync(); }
    }
    private static void Add(DbCommand command,string name,object value)
    { var parameter=command.CreateParameter();parameter.ParameterName=name;parameter.Value=value;command.Parameters.Add(parameter); }
}
