using Conflumix.Testing;

var root=Environment.GetEnvironmentVariable("CONFLUMIX_DEMO_DIR")??"F:/CONFLUMIX-DEMO";
foreach(var role in new[]{"community","professional","haven"})
{
    var value=LocalDemoCredentials.Load(role,root);
    if(string.IsNullOrWhiteSpace(value["DEMO_EMAIL"])||string.IsNullOrEmpty(value["DEMO_PASSWORD"])||new Uri(value["SUPABASE_URL"]).Scheme!="https")
        throw new InvalidOperationException("Encrypted credential adapter failed.");
    Console.WriteLine(role+": C# private-pipe retrieval PASS; no authentication/business write.");
}
