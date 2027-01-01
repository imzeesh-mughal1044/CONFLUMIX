using Conflumix.Api;
var count=0;
void Check(bool pass,string name){if(!pass)throw new Exception(name);count++;}
foreach(var f in new[]{"daily","weekly","monthly"})Check(ReuseResaleIntelligenceEndpoints.ValidFilters(f,"active","good"),"Valid filter");
foreach(var f in new[]{"hourly","","daily;drop"})Check(!ReuseResaleIntelligenceEndpoints.ValidFilters(f,"all","all"),"Invalid frequency");
Check(!ReuseResaleIntelligenceEndpoints.ValidFilters("daily","pending_payment","all"),"No transaction status as listing status");
Check(!ReuseResaleIntelligenceEndpoints.ValidFilters("daily","active","excellent"),"Invalid condition");
var gb=ReuseBenchmarkEndpoints.SpecificationKey("""{"ram":{"value":1,"unit":"GB"},"model":"One"}""");
var mb=ReuseBenchmarkEndpoints.SpecificationKey("""{"model":" one ","ram":{"value":1000,"unit":"MB"}}""");
Check(gb==mb,"Existing SI storage normalization");
Check(gb!=ReuseBenchmarkEndpoints.SpecificationKey("""{"model":"one","ram":{"value":1,"unit":"GiB"}}"""),"Binary capacity distinct");
Check(gb!=ReuseBenchmarkEndpoints.SpecificationKey("""{"model":"one","ram":{"value":2,"unit":"GB"}}"""),"Different capacity excluded");
Check(gb!=ReuseBenchmarkEndpoints.SpecificationKey("""{"model":"one","ram":{"value":1,"unit":"GB"},"package":2}"""),"Full specification equality");
foreach(var s in new[]{"{}","{\"ram\":null}","{\"ram\":\"unknown\"}","{\"ram\":\"\"}","{\"ram\":{\"value\":1,\"unit\":\"invented\"}}","[]","broken"})Check(ReuseBenchmarkEndpoints.SpecificationKey(s)==null,"Unknown specifications not a cohort");
Console.WriteLine($"{count} isolated RELAY policy and typed-cohort checks passed.");
