using Conflumix.Api;
if(args.Contains("--matching-database")){await MatchingDatabaseChecks.Run();return;}
if(args.Contains("--matching")){MatchingChecks.Run();return;}
if(args.Contains("--storage-cleanup")){await StorageCleanup.Run();return;}
if(args.Contains("--database")){await DatabaseChecks.Run();return;}
var p=HavenNeedRules.Clean(new HavenNeedInput(Title:" Twenty desks ",CategoryId:Guid.NewGuid(),LocalityId:Guid.NewGuid(),Quantity:20,Unit:" Items ",Description:"Desks for the community classroom",IntendedUse:"Provide classroom furniture",Cause:"Education",ResourceName:"Desks",Beneficiaries:"Student groups",HandoverRequirement:"Collect by arrangement"));
int count=0;void Check(bool ok){if(!ok)throw new Exception("HAVEN need rule failed");count++;}
Check(HavenNeedRules.Validate(p,true,new DateOnly(2026,12,18)).Count==0);Check(p.Unit=="items");
foreach(var qty in new[]{0m,-1m,0.0001m,1000000000m,1000000001m})Check(HavenNeedRules.Validate(p with{Quantity=qty},true,DateOnly.FromDateTime(DateTime.UtcNow)).ContainsKey("quantity"));
Check(HavenNeedRules.Validate(p with{Description=""},true,DateOnly.FromDateTime(DateTime.UtcNow)).ContainsKey("description"));
Check(!HavenNeedRules.Validate(p with{Description=""},false,DateOnly.FromDateTime(DateTime.UtcNow)).ContainsKey("description"));
Check(HavenNeedRules.Validate(p with{AcceptedModes=["trove"],AcceptableConditions=["like_new"]},true,DateOnly.FromDateTime(DateTime.UtcNow)).ContainsKey("acceptableConditions"));
foreach(var state in new[]{"draft","published","paused","closed","cancelled","fulfilled","approved","matched","allocated","rejected"})foreach(var operation in new[]{"publish","pause","close","cancel","receive","fulfill"}){
 var next=HavenNeedRules.Next(state,operation);
 if(state is "closed" or "cancelled" or "fulfilled" or "rejected"||operation is "receive" or "fulfill")Check(next is null);else Check(next is null||next is "published" or "paused" or "closed" or "cancelled");
}
Console.WriteLine($"HAVEN need validation and lifecycle: {count} checks passed.");
