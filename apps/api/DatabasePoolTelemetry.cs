using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Conflumix.Api;

public sealed record PoolObservation(int? Used,int? Idle,int? Maximum);
public sealed record DatabaseActivityObservation(long QueryCount,double QueryTotalSeconds,double QueryMaximumSeconds,
    long AcquisitionCount,double AcquisitionTotalSeconds,double AcquisitionMaximumSeconds,long FailedCommands,long AcquisitionFailures,long PoolTimeouts,long PendingRequests);

/// <summary>Collects the installed Npgsql10 public metrics, never runs SQL or
/// opens a diagnostic connection. Fixed pool name prevents connection-string tags.</summary>
public sealed class DatabasePoolTelemetry(ILogger<DatabasePoolTelemetry> logger) : BackgroundService
{
    private readonly object sync=new();
    private int? used,idle,maximum;
    private long queryCount,acquisitionCount,failedCommands,acquisitionFailures,poolTimeouts,pendingRequests;
    private double queryTotal,queryMaximum,acquisitionTotal,acquisitionMaximum;
    private readonly Dictionary<string,long> leaseSources=new(StringComparer.Ordinal);
    public IReadOnlyDictionary<string,long> ActiveLeaseSources(){lock(sync)return leaseSources.Where(x=>x.Value>0).ToDictionary(x=>x.Key,x=>x.Value);}

    public void ObserveActivity(string meter,string instrument,double value,ReadOnlySpan<KeyValuePair<string,object?>> tags)
    {
        if(!double.IsFinite(value))return;
        if(meter=="Npgsql") {
            var approved=false;foreach(var tag in tags)if(tag.Key=="db.client.connection.pool.name"&&tag.Value as string=="conflumix-api")approved=true;
            if(!approved)return;
        } else if(meter!="Conflumix.Database")return;
        lock(sync) {
            if(meter=="Npgsql")switch(instrument) {
                case "db.client.operation.duration" when value>=0:
                    queryCount++;queryTotal+=value;queryMaximum=Math.Max(queryMaximum,value);break;
                case "db.client.operation.failed" when value>=0:failedCommands+=(long)value;break;
                case "db.client.connection.npgsql.timeouts" when value>=0:poolTimeouts+=(long)value;break;
                case "db.client.connection.npgsql.pending_requests":pendingRequests=Math.Max(0,pendingRequests+(long)value);break;
            }
            else switch(instrument) {
                case "conflumix.database.acquire.duration" when value>=0:
                    acquisitionCount++;acquisitionTotal+=value;acquisitionMaximum=Math.Max(acquisitionMaximum,value);break;
                case "conflumix.database.acquire.failed" when value>=0:acquisitionFailures+=(long)value;break;
                case "conflumix.database.lease.active":
                    foreach(var tag in tags)if(tag.Key=="source.operation"&&tag.Value is string name&&name.Length<=120&&name.All(c=>char.IsAsciiLetterOrDigit(c)||c is '.' or '_')) {
                        if(leaseSources.ContainsKey(name)||leaseSources.Count<512)leaseSources[name]=Math.Max(0,leaseSources.GetValueOrDefault(name)+(long)value);
                    }
                    break;
            }
        }
    }
    public DatabaseActivityObservation ActivitySnapshot(){lock(sync)return new(queryCount,queryTotal,queryMaximum,acquisitionCount,acquisitionTotal,acquisitionMaximum,failedCommands,acquisitionFailures,poolTimeouts,pendingRequests);}

    public void Observe(string instrument,long value,ReadOnlySpan<KeyValuePair<string,object?>> tags)
    {
        string? pool=null,state=null;
        foreach(var tag in tags) {
            if(tag.Key=="db.client.connection.pool.name")pool=tag.Value as string;
            if(tag.Key=="db.client.connection.state")state=tag.Value as string;
        }
        if(pool!="conflumix-api"||value<0||value>100000)return;
        lock(sync) {
            if(instrument=="db.client.connection.max")maximum=(int)value;
            if(instrument=="db.client.connection.count"&&state=="used")used=(int)value;
            if(instrument=="db.client.connection.count"&&state=="idle")idle=(int)value;
        }
    }
    public PoolObservation Snapshot(){lock(sync)return new(used,idle,maximum);}

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var listener=new MeterListener();
        listener.InstrumentPublished=(instrument,target)=>{
            if(instrument.Meter.Name=="Npgsql"&&instrument.Name is "db.client.connection.count" or "db.client.connection.max" or "db.client.operation.duration" or "db.client.operation.failed" or "db.client.connection.npgsql.timeouts" or "db.client.connection.npgsql.pending_requests"
                ||instrument.Meter.Name=="Conflumix.Database"&&instrument.Name is "conflumix.database.acquire.duration" or "conflumix.database.acquire.failed" or "conflumix.database.lease.active")target.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<int>((instrument,value,tags,_)=>{Observe(instrument.Name,value,tags);ObserveActivity(instrument.Meter.Name,instrument.Name,value,tags);});
        listener.SetMeasurementEventCallback<long>((instrument,value,tags,_)=>{Observe(instrument.Name,value,tags);ObserveActivity(instrument.Meter.Name,instrument.Name,value,tags);});
        listener.SetMeasurementEventCallback<double>((instrument,value,tags,_)=>ObserveActivity(instrument.Meter.Name,instrument.Name,value,tags));
        listener.Start();
        using var timer=new PeriodicTimer(TimeSpan.FromSeconds(60));
        try {
            while(await timer.WaitForNextTickAsync(stoppingToken)) {
                try {
                listener.RecordObservableInstruments();
                var pool=Snapshot();using var process=Process.GetCurrentProcess();
                logger.LogInformation("Operational snapshot at {Utc:o}: database pool used {Used}, idle {Idle}, maximum {Maximum}; process working set {WorkingSetBytes} bytes, cumulative CPU {CpuSeconds:F3} seconds. Unobserved pool values remain null.",
                    DateTimeOffset.UtcNow,pool.Used,pool.Idle,pool.Maximum,Environment.WorkingSet,process.TotalProcessorTime.TotalSeconds);
                var activity=ActivitySnapshot();
                logger.LogInformation("Database cumulative activity: queries {QueryCount}, query seconds {QuerySeconds:F4}, query maximum seconds {QueryMax:F4}; acquisitions {AcquisitionCount}, acquisition seconds {AcquireSeconds:F4}, acquisition maximum seconds {AcquireMax:F4}; failed commands {FailedCommands}, failed acquisitions {FailedAcquisitions}, pool timeouts {PoolTimeouts}, pending rentals {PendingRentals}. Query duration is client operation time, not database CPU.",
                    activity.QueryCount,activity.QueryTotalSeconds,activity.QueryMaximumSeconds,activity.AcquisitionCount,activity.AcquisitionTotalSeconds,activity.AcquisitionMaximumSeconds,activity.FailedCommands,activity.AcquisitionFailures,activity.PoolTimeouts,activity.PendingRequests);
                logger.LogInformation("Database active lease source methods {LeaseSources}; source identifiers only, no SQL or record identifiers.",System.Text.Json.JsonSerializer.Serialize(ActiveLeaseSources()));
                } catch(Exception error) when(error is not OutOfMemoryException) {
                    logger.LogWarning("Operational metric observation unavailable; category {Category}.",error.GetType().Name);
                }
            }
        } catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested) { }
    }
}
