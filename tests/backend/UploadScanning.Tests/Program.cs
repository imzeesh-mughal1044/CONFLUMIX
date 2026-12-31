using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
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
foreach (var (reply, expected) in new[] { ("stream: OK", MalwareVerdict.Clean), ("stream: Fixture.Signature FOUND", MalwareVerdict.Infected), ("stream: ERROR", MalwareVerdict.Failed) }) {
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
    var scanner=new UploadMalwareScanner(config);
    var firstScan=scanner.ScanAsync(new MemoryStream(payload),default);
    await Task.Delay(100);
    Check(await scanner.ScanAsync(new MemoryStream(payload),default)==MalwareVerdict.Unavailable,"Concurrent scan rejected immediately without queue");
    Check(await firstScan==MalwareVerdict.Failed,"Engine timeout is a failed scan and fails closed");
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
    context.Request.Form = new FormCollection(new Dictionary<string,Microsoft.Extensions.Primitives.StringValues>(), new FormFileCollection {new FormFile(new MemoryStream("%PDF-1.7\nfixture\n%%EOF\n"u8.ToArray()),0,"%PDF-1.7\nfixture\n%%EOF\n"u8.Length,"file","fixture.pdf"){Headers=new HeaderDictionary(),ContentType="application/pdf"}});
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
    var context=Context();var files=new FormFileCollection();for(var i=0;i<9;i++)files.Add(new FormFile(new MemoryStream("%PDF-1.7\nfixture\n%%EOF\n"u8.ToArray()),0,"%PDF-1.7\nfixture\n%%EOF\n"u8.Length,"file","fixture.pdf"){Headers=new HeaderDictionary(),ContentType="application/pdf"});
    context.Request.Form=new FormCollection(new Dictionary<string,Microsoft.Extensions.Primitives.StringValues>(),files);var called=false;
    var middleware=new UploadScanMiddleware(_=>{called=true;return Task.CompletedTask;},NullLogger<UploadScanMiddleware>.Instance);
    await middleware.InvokeAsync(context,new UploadMalwareScanner(Config(true)));
    Check(!called&&context.Response.StatusCode==413,"Excessive multipart file count denied before scanning/storage");
}

var pdf="%PDF-1.7\nfixture\n%%EOF\n"u8.ToArray();
foreach(var name in new[]{"valid.pdf","report.v2.pdf","charity evidence.pdf"})
    Check(UploadFileRules.SafeName(name,"application/pdf"),"Legitimate document names supported");
foreach(var name in new[]{"../evidence.pdf",@"..\evidence.pdf","C:evidence.pdf","payload.exe.pdf","payload.SVG.pdf","report.pdf.exe","empty..pdf","report.pdf ","report\r.pdf",""})
    Check(!UploadFileRules.SafeName(name,"application/pdf"),"Unsafe or ambiguous filename rejected");
Check(!UploadFileRules.SafeName("report.png","application/pdf"),"Extension/MIME mismatch rejected");
Check(UploadFileRules.ValidContent(pdf,"application/pdf"),"Bounded PDF envelope supported, not malware proof");
Check(!UploadFileRules.ValidContent("<html>fixture</html>"u8.ToArray(),"application/pdf"),"False PDF signature rejected");
Check(!UploadFileRules.ValidContent("%PDF-1.7\ntruncated"u8.ToArray(),"application/pdf"),"Truncated PDF envelope rejected");
Check(!UploadFileRules.ValidContent(pdf,"image/png"),"Content/MIME mismatch rejected");
Check(await UploadFileRules.ReadBoundedAsync(new MemoryStream(new byte[UploadFileRules.MaximumBytes+1]),default) is null,"Actual streamed bytes bounded");
byte[] Webp(uint width,uint height){
    var data=new byte[26];"RIFF"u8.CopyTo(data);BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(4),18);"WEBPVP8L"u8.CopyTo(data.AsSpan(8));
    BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(16),5);data[20]=0x2f;
    BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(21),(width-1)|((height-1)<<14));return data;
}
Check(UploadFileRules.ValidContent(Webp(1,1),"image/webp"),"Lossless WebP dimensions supported");
Check(!UploadFileRules.ValidContent(Webp(16384,16384),"image/webp"),"WebP excessive pixel dimensions rejected");
foreach(var verdict in new[]{MalwareVerdict.Unavailable,MalwareVerdict.Failed,MalwareVerdict.Pending,MalwareVerdict.NotScanned}){
    var context=Context();var called=false;
    var middleware=new UploadScanMiddleware(_=>{called=true;return Task.CompletedTask;},NullLogger<UploadScanMiddleware>.Instance);
    await middleware.InvokeAsync(context,new FixtureScanner(verdict));
    Check(!called&&context.Response.StatusCode==503,"Enabled non-clean verdict must never release upload");
}
{
    var context=Context();context.User=new ClaimsPrincipal(new ClaimsIdentity());var called=false;
    await new UploadScanMiddleware(_=>{called=true;return Task.CompletedTask;},NullLogger<UploadScanMiddleware>.Instance).InvokeAsync(context,new UploadMalwareScanner(Config(false)));
    Check(!called&&context.Response.StatusCode==401,"Anonymous admission denied even with scanner disabled");
}
{
    var context=Context();context.Request.ContentLength=8*1024*1024+1;
    await new UploadScanMiddleware(_=>throw new Exception("Oversize reached endpoint"),NullLogger<UploadScanMiddleware>.Instance).InvokeAsync(context,new UploadMalwareScanner(Config(false)));
    Check(context.Response.StatusCode==413,"Aggregate oversize rejected before parsing");
}
{
    var entered=0;var release=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var both=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var middleware=new UploadScanMiddleware(async _=>{if(Interlocked.Increment(ref entered)==2)both.SetResult();await release.Task;},NullLogger<UploadScanMiddleware>.Instance);
    var scanner=new UploadMalwareScanner(Config(false));
    var first=middleware.InvokeAsync(Context(),scanner);var second=middleware.InvokeAsync(Context(),scanner);
    await both.Task.WaitAsync(TimeSpan.FromSeconds(3));
    var rejected=Context();await middleware.InvokeAsync(rejected,scanner);
    Check(rejected.Response.StatusCode==503&&entered==2,"Third concurrent multipart request rejected without queue");
    release.SetResult();await Task.WhenAll(first,second);
    var next=Context();await middleware.InvokeAsync(next,scanner);
    Check(entered==3,"Admission slots released after normal completion");
}
{
    var invalid=Context();invalid.Request.Form=new FormCollection(new Dictionary<string,Microsoft.Extensions.Primitives.StringValues>(),new FormFileCollection{
        new FormFile(new MemoryStream(pdf),0,pdf.Length,"file","report.exe.pdf"){Headers=new HeaderDictionary(),ContentType="application/pdf"}});
    var reached=false;
    await new UploadScanMiddleware(_=>{reached=true;return Task.CompletedTask;},NullLogger<UploadScanMiddleware>.Instance).InvokeAsync(invalid,new UploadMalwareScanner(Config(false)));
    Check(!reached&&invalid.Response.StatusCode==400,"Default-off scanning still validates malicious filename");
}


{
    var png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAIAAAD91JpzAAAAEklEQVR4nGNkSElhYGBgYgADAAkmAMwSga5sAAAAAElFTkSuQmCC");
    var owner=Guid.NewGuid();var objectPath=$"{owner:D}/{Guid.NewGuid():D}.png";
    var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{
        ["Supabase:Url"]="https://storage.invalid",["Supabase:PublishableKey"]="fixture"}).Build();
    var handler=new StorageFixture(png);
    var verifier=new SellerDocumentVerifier(new HttpClient(handler),config);
    Check(await verifier.VerifyProductMediaAsync(owner,objectPath,"fixture",default) is not null,"Complete valid stored image verified with fake transport");
    Check(await verifier.VerifyProductMediaAsync(Guid.NewGuid(),objectPath,"fixture",default) is null&&handler.Calls==1,"Cross-owner object path rejected before storage HTTP");
    handler.DeclaredLength=12;
    Check(await verifier.VerifyProductMediaAsync(owner,objectPath,"fixture",default) is null,"False Content-Length does not permit header-only verification");
}
{
    // Genuine ASP.NET multipart buffering/cleanup, isolated localhost server, synthetic identity.
    // No Supabase writes and no claim of real JWT/tenant acceptance from this fixture.
    var temp=Path.Combine(Path.GetTempPath(),"conflumix-config09-"+Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(temp);
    var previous=Environment.GetEnvironmentVariable("ASPNETCORE_TEMP");
    Environment.SetEnvironmentVariable("ASPNETCORE_TEMP",temp);
    var builder=WebApplication.CreateBuilder();builder.Logging.ClearProviders();
    builder.WebHost.UseUrls("http://127.0.0.1:0");
    builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o=>{o.MemoryBufferThreshold=65536;o.MultipartBodyLengthLimit=UploadFileRules.MaximumBytes;});
    builder.Services.AddSingleton<IUploadMalwareScanner>(new UploadMalwareScanner(Config(false)));
    await using var app=builder.Build();
    app.Use(async (context,next)=>{context.User=new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub","fixture")],"fixture"));await next(context);});
    app.UseMiddleware<UploadScanMiddleware>();app.MapPost("/upload",()=>Results.Ok());
    try{
        await app.StartAsync();
        var address=app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        using var client=new HttpClient();
        using var multipart=new MultipartFormDataContent();
        var bytes=Enumerable.Repeat((byte)' ',96000).ToArray();
        "%PDF-1.7\n"u8.CopyTo(bytes);"%%EOF\n"u8.CopyTo(bytes.AsSpan(bytes.Length-6));
        var body=new ByteArrayContent(bytes);body.Headers.ContentType=new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
        multipart.Add(body,"file","buffering.pdf");
        using var response=await client.PostAsync(address+"/upload",multipart);
        Check(response.StatusCode==HttpStatusCode.OK&&response.Headers.GetValues("X-Conflumix-Malware-Scan").Single()=="not-scanned","Real buffered multipart preserves truthful default-off verdict");
        for(var i=0;i<20&&Directory.GetFiles(temp).Length>0;i++)await Task.Delay(50);
        Check(Directory.GetFiles(temp).Length==0,"Request-completion cleanup removes ASP.NET temporary upload buffers");
        using var invalidForm=new MultipartFormDataContent();
        var invalidBytes=Enumerable.Repeat((byte)'x',96000).ToArray();
        var invalidBody=new ByteArrayContent(invalidBytes);invalidBody.Headers.ContentType=new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
        invalidForm.Add(invalidBody,"file","malformed.pdf");
        using var invalidResponse=await client.PostAsync(address+"/upload",invalidForm);
        Check(invalidResponse.StatusCode==HttpStatusCode.BadRequest,"Real buffered malformed content is rejected before endpoint");
        for(var i=0;i<20&&Directory.GetFiles(temp).Length>0;i++)await Task.Delay(50);
        Check(Directory.GetFiles(temp).Length==0,"Rejected request also cleans temporary upload buffers");
    }finally{
        await app.StopAsync();Environment.SetEnvironmentVariable("ASPNETCORE_TEMP",previous);
        if(Directory.GetFiles(temp).Length==0)Directory.Delete(temp);
    }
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

sealed class FixtureScanner(MalwareVerdict verdict) : IUploadMalwareScanner {
    public bool Enabled=>true;
    public Task<MalwareVerdict> ScanAsync(Stream stream,CancellationToken ct)=>Task.FromResult(verdict);
}

sealed class StorageFixture(byte[] bytes) : HttpMessageHandler {
    public int Calls {get;private set;}
    public long? DeclaredLength {get;set;}
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct) {
        Calls++;
        var response=new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(bytes)};
        response.Content.Headers.ContentType=new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        if(DeclaredLength is long length)response.Content.Headers.ContentLength=length;
        return Task.FromResult(response);
    }
}
