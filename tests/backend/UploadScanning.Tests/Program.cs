using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Text;
using Conflumix.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

// This is a protocol emulator, NOT a ClamAV engine or an EICAR acceptance test.
var checks = 0;
void Check(bool value, string label) { if (!value) throw new Exception(label); checks++; }
IConfiguration Config(bool enabled, int port = 3310, string host = "127.0.0.1") => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {
    ["MalwareScan:Enabled"] = enabled.ToString(), ["MalwareScan:Port"] = port.ToString(), ["MalwareScan:Host"] = host
}).Build();
var payload = Encoding.UTF8.GetBytes("harmless protocol fixture");
Check(await new UploadMalwareScanner(Config(false)).ScanAsync(new MemoryStream(payload), default) == MalwareVerdict.NotScanned, "Disabled scanner must not claim clean");
Check(await new UploadMalwareScanner(Config(true, host:"192.0.2.1")).ScanAsync(new MemoryStream(payload), default) == MalwareVerdict.Unavailable, "Unauthenticated remote clamd TCP forbidden");
Check(await new UploadMalwareScanner(Config(true,0)).ScanAsync(new MemoryStream(payload),default)==MalwareVerdict.Unavailable,"Invalid engine port fails closed");
Check(await new UploadMalwareScanner(Config(true)).ScanAsync(new MemoryStream(),default)==MalwareVerdict.Unavailable,"Empty input is not an antivirus clean result");
Check(await new UploadMalwareScanner(Config(true)).ScanAsync(new MemoryStream(new byte[UploadMalwareScanner.MaximumBytes+1]),default)==MalwareVerdict.TooLarge,"Seekable oversize rejected before connection");
foreach (var (reply, expected) in new[] { ("stream: OK", MalwareVerdict.Clean), ("stream: Fixture.Signature FOUND", MalwareVerdict.Infected), ("stream: ERROR", MalwareVerdict.Unavailable) }) {
    var (port, server) = Fixture(reply, DateTimeOffset.UtcNow);
    var verdict = await new UploadMalwareScanner(Config(true, port)).ScanAsync(new MemoryStream(payload), default);
    await server;
    Check(verdict == expected, "Exact scanner verdict required");
}
{
    var (port, server) = Fixture("unused", DateTimeOffset.UtcNow.AddDays(-2), versionOnly:true);
    Check(await new UploadMalwareScanner(Config(true,port)).ScanAsync(new MemoryStream(payload),default) == MalwareVerdict.Unavailable, "Stale signatures must fail closed");
    await server;
}
{
    var listener = new TcpListener(IPAddress.Loopback,0);listener.Start();var port=((IPEndPoint)listener.LocalEndpoint).Port;listener.Stop();
    Check(await new UploadMalwareScanner(Config(true,port)).ScanAsync(new MemoryStream(payload),default) == MalwareVerdict.Unavailable, "Unavailable engine cannot release uploads");
}
{
    var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();var port=((IPEndPoint)listener.LocalEndpoint).Port;
    var engine=Task.Run(async()=>{try{using var client=await listener.AcceptTcpClientAsync();await Task.Delay(2500);}finally{listener.Stop();}});
    var config=Config(true,port);config["MalwareScan:TimeoutSeconds"]="2";
    var started=System.Diagnostics.Stopwatch.StartNew();
    Check(await new UploadMalwareScanner(config).ScanAsync(new MemoryStream(payload),default)==MalwareVerdict.Unavailable,"Engine timeout fails closed");
    Check(started.Elapsed<TimeSpan.FromSeconds(5),"Configured timeout is bounded");await engine;
}
{
    using var cancelled=new CancellationTokenSource();cancelled.Cancel();
    try{await new UploadMalwareScanner(Config(true)).ScanAsync(new MemoryStream(payload),cancelled.Token);throw new Exception("Cancellation ignored");}
    catch(OperationCanceledException){checks++;}
}
var services = new ServiceCollection().AddLogging().AddOptions().BuildServiceProvider();
DefaultHttpContext Context() {
    var context = new DefaultHttpContext { RequestServices = services, User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub","fixture-owner")],"fixture")) };
    context.Request.ContentType = "multipart/form-data; boundary=fixture";
    context.Request.Form = new FormCollection(new Dictionary<string,Microsoft.Extensions.Primitives.StringValues>(), new FormFileCollection {new FormFile(new MemoryStream(payload),0,payload.Length,"file","fixture.txt")});
    context.Response.Body = new MemoryStream();
    return context;
}
{
    var context=Context();var called=false;
    var middleware=new UploadScanMiddleware(_=>{called=true;return Task.CompletedTask;},NullLogger<UploadScanMiddleware>.Instance);
    await middleware.InvokeAsync(context,new UploadMalwareScanner(Config(false)));
    Check(called && context.Response.Headers["X-Conflumix-Malware-Scan"] == "not-scanned","Legacy uploads must not be mislabeled clean");
}
{
    var context=Context();var called=false;var(port,server)=Fixture("stream: Fixture.Signature FOUND",DateTimeOffset.UtcNow);
    var middleware=new UploadScanMiddleware(_=>{called=true;return Task.CompletedTask;},NullLogger<UploadScanMiddleware>.Instance);
    await middleware.InvokeAsync(context,new UploadMalwareScanner(Config(true,port)));await server;
    Check(!called&&context.Response.StatusCode==422,"Detected upload must never reach storage/business handler");
    Check(context.Response.Headers.CacheControl.ToString().Contains("no-store"),"Rejected upload is private");
}
{
    var context=Context();var files=new FormFileCollection();for(var i=0;i<9;i++)files.Add(new FormFile(new MemoryStream(payload),0,payload.Length,"file","fixture.txt"));
    context.Request.Form=new FormCollection(new Dictionary<string,Microsoft.Extensions.Primitives.StringValues>(),files);var called=false;
    var middleware=new UploadScanMiddleware(_=>{called=true;return Task.CompletedTask;},NullLogger<UploadScanMiddleware>.Instance);
    await middleware.InvokeAsync(context,new UploadMalwareScanner(Config(true)));
    Check(!called&&context.Response.StatusCode==413,"Excessive multipart file count denied before scanning/storage");
}
Console.WriteLine($"PASS: {checks} upload scan protocol/failure/guard assertions. Engine emulator only; genuine ClamAV/EICAR remains unverified.");

static (int Port, Task Server) Fixture(string reply, DateTimeOffset updated, bool versionOnly=false) {
    var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();var port=((IPEndPoint)listener.LocalEndpoint).Port;
    var task=Task.Run(async()=>{
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try{
            using(var version=await listener.AcceptTcpClientAsync(timeout.Token)){
                await using var stream=version.GetStream();var command=new byte[9];await stream.ReadExactlyAsync(command,timeout.Token);
                if(Encoding.ASCII.GetString(command)!="zVERSION\0")throw new Exception("Expected clamd VERSION command");
                var message="ClamAV fixture/1/"+updated.ToString("ddd MMM dd HH:mm:ss yyyy",CultureInfo.InvariantCulture)+"\0";
                await stream.WriteAsync(Encoding.ASCII.GetBytes(message),timeout.Token);
            }
            if(versionOnly)return;
            using var client=await listener.AcceptTcpClientAsync(timeout.Token);await using var channel=client.GetStream();
            var header=new byte[10];await channel.ReadExactlyAsync(header,timeout.Token);
            if(Encoding.ASCII.GetString(header)!="zINSTREAM\0")throw new Exception("Expected INSTREAM, never a filesystem path");
            var size=new byte[4];var total=0;
            for(;;){await channel.ReadExactlyAsync(size,timeout.Token);var count=BinaryPrimitives.ReadInt32BigEndian(size);if(count==0)break;if(count<0||count>16384)throw new Exception("Invalid chunk bound");var bytes=new byte[count];await channel.ReadExactlyAsync(bytes,timeout.Token);total+=count;}
            if(total==0)throw new Exception("File bytes were not scanned");
            await channel.WriteAsync(Encoding.ASCII.GetBytes(reply+"\0"),timeout.Token);
        }finally{listener.Stop();}
    });return(port,task);
}
