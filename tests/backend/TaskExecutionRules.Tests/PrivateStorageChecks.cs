#nullable enable
using System.Net;
using Conflumix.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

static class PrivateStorageChecks
{
    public static async Task Run()
    {
        var path = $"{Guid.NewGuid():D}/{Guid.NewGuid():D}";
        IConfiguration Config(string? secret) => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {
            ["Supabase:Url"]="https://example.supabase.co", ["Supabase:PublishableKey"]="sb_publishable_test", ["Supabase:SecretKey"]=secret
        }).Build();
        using var owner=ForgePrivateStorage.CreateRequest(Config(null),HttpMethod.Get,path,"Bearer owner-test-jwt");
        if(owner?.Headers.Authorization?.Parameter!="owner-test-jwt" || owner.Headers.GetValues("apikey").Single()!="sb_publishable_test")throw new Exception("Uploader Storage authorization failed");
        if(ForgePrivateStorage.CreateRequest(Config(null),HttpMethod.Get,path) is not null)throw new Exception("Missing participant secret was ignored");
        using var modern=ForgePrivateStorage.CreateRequest(Config("sb_secret_test"),HttpMethod.Get,path);
        if(modern is null || modern.Headers.Authorization is not null || modern.Headers.GetValues("apikey").Single()!="sb_secret_test")throw new Exception("Modern key was misused as a JWT");
        using var legacy=ForgePrivateStorage.CreateRequest(Config("legacy-test-jwt"),HttpMethod.Get,path);
        if(legacy?.Headers.Authorization?.Parameter!="legacy-test-jwt")throw new Exception("Legacy key compatibility failed");
        if(ForgePrivateStorage.CreateRequest(Config("sb_secret_test"),HttpMethod.Get,"../other-bucket/file") is not null)throw new Exception("Invalid object path accepted");
        var bytes=new byte[]{37,80,68,70,45,49,46,55};
        foreach(var actor in new[]{"publisher","solver"})
        {
            using var client=new HttpClient(new Stub(_=>new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(bytes)}));
            using var request=new HttpRequestMessage(HttpMethod.Get,"https://example.invalid/file");
            var context=new DefaultHttpContext();
            var result=await ForgePrivateStorage.DownloadAsync(client,request,"application/pdf","Original name.pdf",context,CancellationToken.None);
            if(result is not Microsoft.AspNetCore.Http.HttpResults.FileContentHttpResult file || file.FileDownloadName!="Original name.pdf" || file.ContentType!="application/pdf" || !file.FileContents.Span.SequenceEqual(bytes))throw new Exception($"{actor} file response changed");
            if(context.Response.Headers.CacheControl!="private, no-store" || context.Response.Headers.XContentTypeOptions!="nosniff")throw new Exception("Private response headers missing");
        }
        foreach(var status in new[]{HttpStatusCode.NotFound,HttpStatusCode.Unauthorized,HttpStatusCode.Forbidden,HttpStatusCode.ServiceUnavailable})
        {
            using var client=new HttpClient(new Stub(_=>new HttpResponseMessage(status)));
            using var request=new HttpRequestMessage(HttpMethod.Get,"https://example.invalid/file");
            var result=await ForgePrivateStorage.DownloadAsync(client,request,"application/pdf","file.pdf",new DefaultHttpContext(),CancellationToken.None);
            if((result as IStatusCodeHttpResult)?.StatusCode!=(status==HttpStatusCode.NotFound?404:503))throw new Exception("Storage error was misclassified");
        }
        using(var client=new HttpClient(new Stub(_=>throw new HttpRequestException("offline"))))
        using(var request=new HttpRequestMessage(HttpMethod.Get,"https://example.invalid/file"))
        {
            var result=await ForgePrivateStorage.DownloadAsync(client,request,"application/pdf","file.pdf",new DefaultHttpContext(),CancellationToken.None);
            if((result as IStatusCodeHttpResult)?.StatusCode!=503)throw new Exception("Network error was not retryable");
        }
        foreach(var size in new[]{0,5242881})
        {
            using var client=new HttpClient(new Stub(_=>new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(new byte[size])}));
            using var request=new HttpRequestMessage(HttpMethod.Get,"https://example.invalid/file");
            var result=await ForgePrivateStorage.DownloadAsync(client,request,"application/pdf","file.pdf",new DefaultHttpContext(),CancellationToken.None);
            if((result as IStatusCodeHttpResult)?.StatusCode!=(size==0?404:503))throw new Exception("Invalid stored size accepted");
        }
        Console.WriteLine("Private Storage checks passed: 5 credential/path cases, 2 role-labelled file responses, 7 failure/size cases. Uses simulated Storage, not authenticated participant HTTP.");
    }
    sealed class Stub(Func<HttpRequestMessage,HttpResponseMessage> respond):HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)=>Task.FromResult(respond(request));
    }
}
