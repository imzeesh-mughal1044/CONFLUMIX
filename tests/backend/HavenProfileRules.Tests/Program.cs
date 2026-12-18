using Conflumix.Api;

if(args.Contains("--database")){await HavenDatabaseChecks.Run();return;}
if(args.Contains("--analytics-database")){await HavenAnalyticsDatabaseChecks.Run();return;}

var checks=0;
void Check(bool condition,string label){if(!condition)throw new Exception(label);checks++;}
var complete=HavenProfileRules.Clean(new HavenProfileInput(Name:" Helping Hands ",OrganizationType:"ngo",Mission:"Local support",Description:"Provide practical help",Email:"office@example.org",Phone:"+923001234567",Address:"Office",City:"Karachi",OperationalArea:"Karachi",Representative:"Representative",Designation:"Coordinator",BeneficiaryGroups:[" Families ","families"]));
Check(complete.Name=="Helping Hands","Trim name");
Check(complete.BeneficiaryGroups!.Length==1,"Deduplicate beneficiary labels");
Check(HavenProfileRules.Missing(complete).Length==0,"Complete operational fields");
Check(HavenProfileRules.Validate(complete,true,2026).Count==0,"No compulsory evidence or verification");
foreach(var field in HavenProfileRules.Required){
    var json=System.Text.Json.JsonSerializer.SerializeToNode(complete,System.Text.Json.JsonSerializerOptions.Web)!.AsObject();
    json[field]=field=="beneficiaryGroups"?new System.Text.Json.Nodes.JsonArray():System.Text.Json.Nodes.JsonValue.Create("");
    var missing=System.Text.Json.JsonSerializer.Deserialize<HavenProfileInput>(json,System.Text.Json.JsonSerializerOptions.Web)!;
    Check(HavenProfileRules.Validate(missing,true,2026).ContainsKey(field),$"Required {field}");
}
Check(HavenProfileRules.Validate(new HavenProfileInput(Name:"Draft"),false,2026).Count==0,"Incomplete draft supported");
Check(HavenProfileRules.Validate(complete with{Email="Wrong <office@example.org>"},true,2026).ContainsKey("email"),"Reject display-name email");
Check(HavenProfileRules.Validate(complete with{Phone="123"},true,2026).ContainsKey("phone"),"Invalid phone");
Check(HavenProfileRules.Validate(complete with{Website="javascript:alert(1)"},true,2026).ContainsKey("website"),"Unsafe URL");
Check(HavenProfileRules.Validate(complete with{Website="https://user:secret@example.org"},true,2026).ContainsKey("website"),"URL credentials");
Check(HavenProfileRules.Validate(complete with{EstablishmentYear=2027},true,2026).ContainsKey("establishmentYear"),"Future year");
Check(HavenProfileRules.Validate(complete with{OrganizationType="verified"},true,2026).ContainsKey("organizationType"),"Verification is not type");
Check(HavenProfileRules.Validate(complete with{SocialLinks=Enumerable.Repeat("https://example.org",11).ToArray()},true,2026).ContainsKey("socialLinks"),"Bound social inputs");
Check(HavenProfileRules.Validate(complete with{Description=new string('a',4001)},true,2026).ContainsKey("description"),"Bound descriptions");
Console.WriteLine($"HAVEN profile rules: {checks} checks passed.");
