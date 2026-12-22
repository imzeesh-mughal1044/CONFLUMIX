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

sealed class Host:IHostEnvironment {
    public string EnvironmentName{get;set;}="Production";
    public string ApplicationName{get;set;}="Deployment.Tests";
    public string ContentRootPath{get;set;}=".";
    public IFileProvider ContentRootFileProvider{get;set;}=new NullFileProvider();
}
