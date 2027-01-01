using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Text.Json;
using Npgsql;

namespace Conflumix.Api;

/// <summary>Bounded per-cycle client measurements. Never collects SQL, parameters or identities.</summary>
internal sealed class HavenMatchingCycle : IDisposable
{
    private static readonly AsyncLocal<HavenMatchingCycle?> Current = new();
    private static readonly MeterListener Listener = CreateListener();
    private readonly HavenMatchingCycle? previous;
    private readonly ILogger logger;
    private readonly long started = Stopwatch.GetTimestamp();
    private readonly List<object> commands = [];
    private long transactionStarted;
    private long transactionEnded;
    private readonly Guid cycleId = Guid.NewGuid();
    private int? backendPid;
    private DateTime? snapshotStartedAt;
    private double? snapshotAgeAfterCommitSeconds;
    private double? acquisitionMs;
    private double commandMs;
    private double? snapshotAgeSeconds;
    private int commandCount;
    private string phase = "admission";
    private readonly string source;
    private string outcome = "not_committed_or_unconfirmed";

    internal HavenMatchingCycle(string source, ILogger logger)
    {
        this.source = source; this.logger = logger;
        previous = Current.Value; Current.Value = this;
        _ = Listener;
    }
    internal static void Phase(string value) { if (Current.Value is {} cycle) cycle.phase = value; }
    internal void Acquired() => acquisitionMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
    internal void TransactionStarted() => transactionStarted = Stopwatch.GetTimestamp();
    internal void TransactionEnded() => transactionEnded = Stopwatch.GetTimestamp();
    internal void Outcome(string value) => outcome = value;
    internal void Failed(Exception error)
    {
        if (outcome != "committed") outcome = error is OperationCanceledException ? "cancelled" : "failed";
        // Cancellation/failure is not proof of server rollback or a retry authorization.
    }
    internal static void LockObserved(bool acquired,int backend,DateTime snapshot,string application)
    {
        if(Current.Value is not {} cycle)return;
        cycle.backendPid=backend;cycle.snapshotStartedAt=snapshot;
        var safeApplication=application.Length<=80 && application.All(c=>char.IsAsciiLetterOrDigit(c)||c is '.' or '-' or '_' or ' ')?application:"unclassified";
        cycle.logger.LogInformation("HAVEN matching lock observation {Report}",JsonSerializer.Serialize(new {
            cycle.cycleId,source=cycle.source,processId=Environment.ProcessId,backendPid=backend,
            transactionStartedAt=snapshot,applicationName=safeApplication,lockAcquired=acquired,
            lockKey=72006001,observedAt=DateTimeOffset.UtcNow
        }));
    }
    internal async Task AfterCommit(NpgsqlConnection connection,CancellationToken ct)
    {
        if(snapshotStartedAt is not {} snapshot)return;
        Phase("after_commit_age");
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);deadline.CancelAfter(TimeSpan.FromSeconds(2));
        try {
            await using var query=new NpgsqlCommand("SELECT extract(epoch FROM clock_timestamp()-@snapshot)::double precision",connection);
            query.Parameters.AddWithValue("snapshot",snapshot);
            snapshotAgeAfterCommitSeconds=(double)(await query.ExecuteScalarAsync(deadline.Token))!;
        } catch(Exception error)when(error is NpgsqlException or OperationCanceledException or TimeoutException) {
            // A failed diagnostic after COMMIT must not turn a committed evaluation into a reported failure.
            logger.LogWarning("Matching post-commit age measurement unavailable; category {Category}.",error.GetType().Name);
        }
    }
    internal async Task Snapshot(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken ct)
    {
        Phase("snapshot_age");
        await using var query = new NpgsqlCommand("SELECT extract(epoch FROM clock_timestamp()-transaction_timestamp())::double precision", connection, transaction);
        snapshotAgeSeconds = (double)(await query.ExecuteScalarAsync(ct))!;
    }
    private static MeterListener CreateListener()
    {
        var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, target) =>
        {
            if (instrument.Meter.Name == "Npgsql" && instrument.Name == "db.client.operation.duration")
                target.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<double>((_, seconds, _, _) =>
        {
            if (Current.Value is not {} cycle || !double.IsFinite(seconds) || seconds < 0) return;
            cycle.commandCount++; cycle.commandMs += seconds * 1000;
            if (cycle.commands.Count < 4096) cycle.commands.Add(new { ordinal = cycle.commandCount, phase = cycle.phase, clientMs = seconds * 1000 });
        });
        listener.Start(); return listener;
    }
    public void Dispose()
    {
        var wallMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        var transactionMs = transactionStarted == 0 ? (double?)null : transactionEnded == 0
            ? Stopwatch.GetElapsedTime(transactionStarted).TotalMilliseconds
            : Stopwatch.GetElapsedTime(transactionStarted,transactionEnded).TotalMilliseconds;
        Current.Value = previous;
        logger.LogInformation("HAVEN matching cycle {Report}", JsonSerializer.Serialize(new {
            cycleId,source,processId=Environment.ProcessId,backendPid,snapshotStartedAt,outcome,wallMs,acquisitionMs,transactionMs,
            transactionDurationIsUpperBound=transactionStarted!=0 && transactionEnded==0,
            commandCount,clientCommandMs=commandMs,
            acquisitionCompleted = acquisitionMs.HasValue,
            acquisitionAttemptUpperBoundMs = acquisitionMs ?? wallMs,
            outsideClientCommandsMs = acquisitionMs.HasValue ? Math.Max(0, wallMs-acquisitionMs.Value-commandMs) : (double?)null,
            snapshotAgeBeforeCommitSeconds = snapshotAgeSeconds,
            snapshotAgeAfterCommitSeconds,
            remainingFreshnessAfterCommitSeconds=snapshotAgeAfterCommitSeconds is {} age?Math.Max(0,HavenMatchingFreshness.MaximumAgeSeconds-age):(double?)null,
            commandsTruncated = commandCount > commands.Count, commands,
            timingScope = "Client operations include network and reader residence; outside time includes application, scheduling and uninstrumented transaction control. Not PostgreSQL CPU."
        }));
    }
}
