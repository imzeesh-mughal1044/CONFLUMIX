using System.Diagnostics;
using System.Diagnostics.Metrics;
using Npgsql;
using System.Data;
using System.Runtime.CompilerServices;

namespace Conflumix.Api;

/// <summary>Measures a pool rental, including queue/physical connection time.
/// No SQL, connection strings, hosts, users or exception messages are tags.</summary>
public static class DatabaseConnectionTelemetry
{
    private static readonly Meter Meter=new("Conflumix.Database","1.0.0");
    private static readonly Histogram<double> Acquisition=Meter.CreateHistogram<double>("conflumix.database.acquire.duration","s");
    private static readonly Counter<long> Failures=Meter.CreateCounter<long>("conflumix.database.acquire.failed");
    private static readonly UpDownCounter<long> Leases=Meter.CreateUpDownCounter<long>("conflumix.database.lease.active");
    private static readonly Histogram<double> LeaseDuration=Meter.CreateHistogram<double>("conflumix.database.lease.duration","s");

    public static async ValueTask<NpgsqlConnection> OpenObservedConnectionAsync(this NpgsqlDataSource source,CancellationToken ct=default,
        [CallerMemberName]string member="",[CallerFilePath]string file="")
    {
        var start=Stopwatch.GetTimestamp();
        try {
            var connection=await source.OpenConnectionAsync(ct);
            var name=Path.GetFileNameWithoutExtension(file)+"."+member;
            if(name.Length>120||name.Any(c=>!char.IsAsciiLetterOrDigit(c)&&c is not ('.' or '_')))name="unclassified";
            var tag=new KeyValuePair<string,object?>("source.operation",name);
            var leased=Stopwatch.GetTimestamp();var ended=0;
            StateChangeEventHandler? onState=null;
            onState=(_,state)=>{
                if(state.CurrentState is ConnectionState.Closed or ConnectionState.Broken&&Interlocked.Exchange(ref ended,1)==0) {
                    connection.StateChange-=onState;
                    Leases.Add(-1,tag);LeaseDuration.Record(Stopwatch.GetElapsedTime(leased).TotalSeconds,tag);
                }
            };
            connection.StateChange+=onState;Leases.Add(1,tag);
            return connection;
        }
        catch(Exception error) {
            var category=error is OperationCanceledException?"cancelled":error is TimeoutException||error.InnerException is TimeoutException?"timeout":"unavailable";
            Failures.Add(1,new KeyValuePair<string,object?>("failure.category",category));
            throw;
        }
        finally { Acquisition.Record(Stopwatch.GetElapsedTime(start).TotalSeconds); }
    }
}
