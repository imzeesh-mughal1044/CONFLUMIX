using Conflumix.Api;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.DependencyInjection;

var baseline = new Dictionary<string,string?> {
    ["Analytics:BaseUrl"]="https://analytics.example.invalid", ["Analytics:ApiKey"]=new string('x',32),
    ["Supabase:Url"]="https://project.supabase.co", ["Safepay:ReturnBaseUrl"]="https://web.example.invalid",
    ["Cors:AllowedOrigins:0"]="https://web.example.invalid", ["SharedLifecycle:EnableTransitions"]="false",
    ["Database:MaxPoolSize"]="4", ["Database:UseTransactionPool"]="false",
    ["ConnectionStrings:Conflumix"]="Host=example.pooler.supabase.com;Port=5432;Username=restricted;Password=dummy;SSL Mode=Require;Minimum Pool Size=0;Maximum Pool Size=4;No Reset On Close=false;Max Auto Prepare=0;Multiplexing=false"
};
int checks=0;
void Validate(Dictionary<string,string?> values,string environment="Production") => ProductionDeployment.Validate(new ConfigurationBuilder().AddInMemoryCollection(values).Build(),new Host {EnvironmentName=environment});
Validate(baseline);checks++;
foreach(var (key,value) in new (string,string?)[] {
    ("Analytics:BaseUrl",null),("Analytics:BaseUrl","http://127.0.0.1:8000"),("Analytics:BaseUrl","http://analytics.example.invalid"),
    ("Analytics:ApiKey",""),("Analytics:ApiKey","short"),("Supabase:Url","http://project.supabase.co"),
    ("Safepay:ReturnBaseUrl","http://localhost:3000"),("Cors:AllowedOrigins:0","*"),
    ("Cors:AllowedOrigins:0","https://web.example.invalid/"),("Cors:AllowedOrigins:0","https://web.example.invalid/path"),
    ("SharedLifecycle:EnableTransitions","true"),("Database:UseTransactionPool","true"),("Database:MaxPoolSize","5"),
    ("ConnectionStrings:Conflumix",null)
}) {
    var altered=new Dictionary<string,string?>(baseline){[key]=value};
    try { Validate(altered); throw new Exception($"Accepted unsafe setting {key}"); }
    catch(InvalidOperationException) { checks++; }
}
foreach(var suffix in new[]{"Port=6543","SSL Mode=Disable","Username=postgres","No Reset On Close=true","Minimum Pool Size=1","Max Auto Prepare=10","Multiplexing=true"}) {
    var altered=new Dictionary<string,string?>(baseline){["ConnectionStrings:Conflumix"]=baseline["ConnectionStrings:Conflumix"]+";"+suffix};
    try { Validate(altered);throw new Exception("Accepted unsafe database setting"); }
    catch(InvalidOperationException) { checks++; }
}
Validate([],"Development");checks++;
var services = new ServiceCollection();
var config = new ConfigurationBuilder().AddInMemoryCollection(baseline).Build();
ProductionDeployment.ConfigureAnalytics(services, config);
using var provider=services.BuildServiceProvider();
var factory=provider.GetRequiredService<IHttpClientFactory>();
using var analytical=factory.CreateClient(ProductionDeployment.AnalyticsClient);
if(analytical.DefaultRequestHeaders.GetValues("X-Conflumix-Analytics-Key").Single()!=baseline["Analytics:ApiKey"])throw new Exception("Missing analytical service key");checks++;
using var ordinary=factory.CreateClient();
if(ordinary.DefaultRequestHeaders.Contains("X-Conflumix-Analytics-Key"))throw new Exception("Service key leaked to ordinary clients");checks++;
var handler=provider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(ProductionDeployment.AnalyticsClient);
while(handler is DelegatingHandler delegated)handler=delegated.InnerHandler!;
if(handler is not HttpClientHandler transport||transport.AllowAutoRedirect)throw new Exception("Analytical client must refuse redirects");checks++;
Console.WriteLine($"PASS {checks} deployment configuration checks; no network or database writes.");

var accessor = new Microsoft.AspNetCore.Http.HttpContextAccessor();
var scopeSink = new ScopeSink();
using var scopeHandler = new AnalyticsContextHandler(accessor, Microsoft.Extensions.Logging.Abstractions.NullLogger<AnalyticsContextHandler>.Instance) { InnerHandler = scopeSink };
using var scopedClient = new HttpClient(scopeHandler);
foreach(var subject in new[]{"11111111-1111-4111-8111-111111111111","22222222-2222-4222-8222-222222222222"}) {
    accessor.HttpContext=new Microsoft.AspNetCore.Http.DefaultHttpContext { User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity([new System.Security.Claims.Claim("sub",subject)],"fixture")) };
    using var request = new HttpRequestMessage(HttpMethod.Post,"https://analytics.example.invalid/fixture");
    request.Headers.Add("X-Conflumix-Analytics-Scope","caller-forgery");using var result=await scopedClient.SendAsync(request);
    if(scopeSink.Scope!=subject)throw new Exception("Analytics account scope was not server derived");checks++;
}
accessor.HttpContext=null;
using(var request=new HttpRequestMessage(HttpMethod.Post,"https://analytics.example.invalid/fixture")) {
    request.Headers.Add("X-Conflumix-Analytics-Scope","caller-forgery");using var result=await scopedClient.SendAsync(request);
    if(scopeSink.Scope!="public")throw new Exception("Anonymous scope was forged");checks++;
}
Console.WriteLine($"PASS {checks} total deployment and server-derived analytics scope checks.");

sealed class ScopeSink:HttpMessageHandler {
    public string? Scope {get;private set;}
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct) {
        Scope=request.Headers.GetValues("X-Conflumix-Analytics-Scope").Single();
        return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
    }
}

sealed class Host:IHostEnvironment {
    public string EnvironmentName{get;set;}="Production";
    public string ApplicationName{get;set;}="Deployment.Tests";
    public string ContentRootPath{get;set;}=".";
    public IFileProvider ContentRootFileProvider{get;set;}=new NullFileProvider();
}
