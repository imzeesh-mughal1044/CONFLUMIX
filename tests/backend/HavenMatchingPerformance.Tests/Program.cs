using Microsoft.Extensions.Configuration;
using Conflumix.Api;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using System.Text.Json;

var checks=0;
void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;}
var schedule=new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
Check(HavenMatchingSchedule.Enabled(schedule),"Scheduled matching defaults on");
var paused=new Microsoft.Extensions.Configuration.ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{HavenMatchingSchedule.ConfigurationKey,"false"}}).Build();
Check(!HavenMatchingSchedule.Enabled(paused),"Explicit server configuration can pause only the scheduler");
MatchingChecks.Run(); // Actual existing eligibility/ranking/units/unknown-evidence fixtures.

var category=Guid.Parse("130c2a30-8c8a-429a-8e91-51804165abf1");
var attribute=new HavenAttribute(Guid.Parse("106903a8-65c8-457c-ac65-e806d8627cfc"),"ram","RAM","text",null);
var actor=Guid.NewGuid();
var candidate=new HavenMatchCandidate(Guid.NewGuid(),Guid.NewGuid(),"trove",actor,"Laptop for learning","Laptop RAM: 16 GB",category,null,8,70000,"new",[new(attribute,"16 GB")]);
var oldCalls=0;var cachedCalls=0;
var snapshot=new HavenMatchingMemo();
var before=new List<string>();var after=new List<string>();
// Repeated categories, different query titles/modes, limits, missing/contradictory attributes,
// quantity and geographic evidence: compare the ACTUAL scoring engine's complete serialized output.
foreach(var round in Enumerable.Range(0,12))
foreach(var mode in new[]{"trove","reuse"})
foreach(var title in new[]{"Laptop","Laptop for learning","School desk","Laptop charger"})
foreach(var value in new[]{"4 GB","16 GB","unknown"}) {
    oldCalls++;
    var oldDefinitions=new[]{attribute};
    var definitions=await snapshot.Get(("definitions",category.ToString()),()=>{cachedCalls++;return Task.FromResult(new[]{attribute});});
    var row=candidate with {Mode=mode,Quantity=round+1,Attributes=[new(attribute,value)],GeographicCompatibility=round%3==0?null:round%3==1?0:1};
    var requirement=new HavenMarketplaceRequirement(Specifications:[new(attribute.Id,"min",["8 GB"])]);
    before.Add(JsonSerializer.Serialize(HavenMatchingRules.Evaluate(title,"Laptop for classroom learning",20,null,requirement,oldDefinitions,row,true)));
    after.Add(JsonSerializer.Serialize(HavenMatchingRules.Evaluate(title,"Laptop for classroom learning",20,null,requirement,definitions,row,true)));
    Check(before[^1]==after[^1],"Cached lookup changes matching output");
}
Check(cachedCalls==1&&oldCalls==288,"One-snapshot lookup reduction");
var next=new HavenMatchingMemo();
var current=await next.Get(("definitions",category.ToString()),()=>Task.FromResult(new[]{attribute with {Label="Changed in new transaction"}}));
Check(current[0].Label!="RAM","No cache crosses transaction boundaries");
var failureCalls=0;
try{await snapshot.Get<int>(("failure",""),()=>{failureCalls++;throw new OperationCanceledException();});}catch(OperationCanceledException){}
Check(await snapshot.Get(("failure",""),()=>{failureCalls++;return Task.FromResult(42);})==42&&failureCalls==2,"Cancellation must not poison a later lookup");
var none=await snapshot.Get<string?>(("null",""),()=>Task.FromResult<string?>(null));
Check(none is null,"Null values retain their semantics");
var rejected=0;
for(var i=0;i<2;i++)await snapshot.Get(("large",""),()=>{rejected++;return Task.FromResult(257);},n=>n<=256);
Check(rejected==2,"Oversized lookup is not retained");
var bounded=new HavenMatchingMemo();var loads=0;
for(var i=0;i<300;i++)await bounded.Get(("bounded",i.ToString()),()=>{loads++;return Task.FromResult(i);});
await bounded.Get(("bounded","299"),()=>{loads++;return Task.FromResult(299);});
Check(loads==301,"Cache cardinality remains bounded");
var oversized=0;
for(var i=0;i<2;i++)await bounded.Get(("key",new string('a',32769)),()=>{oversized++;return Task.FromResult(1);});
Check(oversized==2,"Large serialized keys are not retained");

// Actual rate limiter, verified immutable subject isolation and no queued expensive work.
HttpContext Context(string subject){var c=new DefaultHttpContext();c.User=new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub",subject)],"fixture"));return c;}
var partition=typeof(HavenMatchingRules).Assembly.GetType("Conflumix.Api.HavenMatchingRefreshAdmission")!.GetMethod("Partition",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)!;
var first=(System.Threading.RateLimiting.RateLimitPartition<string>)partition.Invoke(null,[Context("owner-a")])!;
var other=(System.Threading.RateLimiting.RateLimitPartition<string>)partition.Invoke(null,[Context("owner-b")])!;
Check(first.PartitionKey!=other.PartitionKey,"Independent account rate-limit partitions");
using(var limiter=first.Factory(first.PartitionKey)){
 using var a=limiter.AttemptAcquire(1);using var b=limiter.AttemptAcquire(1);
 Check(a.IsAcquired&&!b.IsAcquired,"One refresh permit, no retry flood");
}
Console.WriteLine(JsonSerializer.Serialize(new{checks,fixtureComparisons=before.Count,uncachedLookups=oldCalls,cachedLookups=cachedCalls,scope="Isolated scoring/cache/admission fixtures; not a PostgreSQL transaction equivalence claim"}));

