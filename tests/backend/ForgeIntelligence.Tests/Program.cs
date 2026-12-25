using Conflumix.Api;
var count=0;
void Check(bool success,string name){if(!success)throw new Exception(name);count++;}
foreach(var role in new[]{"publisher","solver"})Check(ForgeIntelligenceEndpoints.ValidRole(role),"Supported FORGE participant context");
foreach(var role in new[]{"buyer","seller","admin","Publisher","","publisher;drop"})Check(!ForgeIntelligenceEndpoints.ValidRole(role),"Reject invented or malformed context");
foreach(var status in new[]{"all","published","receiving_proposals","under_review","solver_selected","in_progress","submitted","revision","completed","closed","expired","cancelled","disputed"})Check(ForgeIntelligenceEndpoints.ValidStatus(status),"Persisted task state is an eligible filter");
foreach(var status in new[]{"pending_confirmation","paid","accepted","draft","active","","completed;drop"})Check(!ForgeIntelligenceEndpoints.ValidStatus(status),"No proposal/payment/draft state substituted for published task status");
Console.WriteLine($"{count} FORGE analytical filter policy assertions passed.");
