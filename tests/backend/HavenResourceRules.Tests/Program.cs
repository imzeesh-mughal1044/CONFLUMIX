using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Npgsql;
using NpgsqlTypes;

var count=0;void Check(bool ok,string label){if(!ok)throw new Exception(label);count++;}
var p=HavenResourceRules.Clean(new(Title:" Usable books ",CategoryId:Guid.NewGuid(),LocalityId:Guid.NewGuid(),Description:"Usable books for community education",HandoverMethod:"Collection by arrangement"));
Check(HavenResourceRules.Validate(p,true).Count==0,"Valid publication");
foreach(var quantity in new[]{0m,-1m,0.0001m,1000000000m})Check(HavenResourceRules.Validate(p with{Quantity=quantity},true).ContainsKey("quantity"),"Quantity boundary");
Check(HavenResourceRules.Validate(p with{Description=""},false).Count==0,"Private incomplete draft");
Check(HavenResourceRules.Validate(p with{Description=""},true).ContainsKey("description"),"Incomplete publication");
Check(HavenResourceRules.Validate(p with{Unit="invented"},true).ContainsKey("unit"),"Supported unit");
Check(HavenResourceRules.Validate(p with{Condition="sold"},true).ContainsKey("condition"),"No conflated commerce state");
Check(HavenResourceRules.Validate(p with{Availability="unavailable"},true).ContainsKey("availability"),"Unavailable publication");
Check(HavenResourceRules.Clean(p with{Attributes=new(){[Guid.NewGuid().ToString()]=JsonSerializer.SerializeToElement(" ")}}).Attributes!.Count==0,"Missing evidence stays missing");
Console.WriteLine($"Resource rules: {count} passed.");
if(!args.Contains("--database"))return;
using var fixture=JsonDocument.Parse(File.ReadAllText(".tmp/haven-task1-ordinary.json"));var actor=fixture.RootElement.GetProperty("accountId").GetGuid();
var cfg=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").Build();
await using var c=new NpgsqlConnection(cfg.GetConnectionString("Conflumix"));await c.OpenAsync();await using var tx=await c.BeginTransactionAsync();
async Task<object?> Scalar(string sql){await using var q=new NpgsqlCommand(sql,c,tx);return await q.ExecuteScalarAsync();}
async Task Exec(string sql){await using var q=new NpgsqlCommand(sql,c,tx);await q.ExecuteNonQueryAsync();}
Check(await Scalar("SELECT NOT rolsuper AND NOT rolbypassrls FROM pg_roles WHERE rolname=current_user")is true,"Restricted login");
await Exec($"SELECT set_config('app.haven_actor','{actor}',true),set_config('app.haven_public','on',true)");
Check(await Scalar($"SELECT NOT EXISTS(SELECT 1 FROM app.seller_profile WHERE user_id='{actor}') AND NOT EXISTS(SELECT 1 FROM app.haven_organization_profile WHERE owner_user_id='{actor}')")is true,"Ordinary actor has no shop or org");
var id=Guid.NewGuid();var category=(Guid)(await Scalar("SELECT id FROM ref.category WHERE mode='trove' AND name='Laptops' AND is_active"))!;var haven=(Guid)(await Scalar("SELECT id FROM ref.category WHERE mode='haven' AND name='Education and Books'"))!;var locality=(Guid)(await Scalar("SELECT id FROM ref.locality WHERE is_active ORDER BY id LIMIT 1"))!;var ram=(Guid)(await Scalar($"SELECT id FROM ref.category_attribute_definition WHERE category_id='{category}' AND key='ram'"))!;
await Exec($"INSERT INTO app.donation_resource(id,donor_user_id,category_id,locality_id,title,slug,description,condition,total_quantity,available_quantity,unit,donor_type,handover_method,status,client_request_id,attributes) VALUES('{id}','{actor}','{category}','{locality}','Laptop controlled supply','{id}','Usable laptop for classroom learning','brand_new_surplus',4,4,'items','individual','Collection by arrangement','active','{id}','{{\"{ram}\":\"16 GB\"}}')");
Check(await Scalar($"SELECT count(*)=1 FROM app.haven_resource_event WHERE resource_id='{id}'")is true,"History trigger");
await Exec($"SELECT set_config('app.haven_actor','{Guid.NewGuid()}',true)");
Check(await Scalar($"WITH changed AS(UPDATE app.donation_resource SET title='Forbidden',version=2 WHERE id='{id}' RETURNING id) SELECT count(*)=0 FROM changed")is true,"Foreign write blocked by RLS");
await Exec($"SELECT set_config('app.haven_actor','{actor}',true)");
await Exec($"DO $$ BEGIN BEGIN UPDATE app.donation_resource SET donor_user_id=gen_random_uuid() WHERE id='{id}';RAISE EXCEPTION 'owner changed';EXCEPTION WHEN insufficient_privilege THEN NULL;END; BEGIN DELETE FROM app.donation_resource WHERE id='{id}';RAISE EXCEPTION 'deleted';EXCEPTION WHEN insufficient_privilege THEN NULL;END; BEGIN UPDATE app.donation_resource SET version=9 WHERE id='{id}';RAISE EXCEPTION 'bad version';EXCEPTION WHEN check_violation THEN NULL;END; END $$");count+=3;
await Exec($"DO $$ BEGIN BEGIN INSERT INTO app.haven_resource_event(resource_id,actor_user_id,version,event_type,to_status,snapshot) VALUES('{id}','{actor}',99,'forged','active','{{}}');RAISE EXCEPTION 'Direct history forge allowed';EXCEPTION WHEN insufficient_privilege THEN NULL;END;END $$");count++;
Check(await Scalar("SELECT NOT has_table_privilege('anon','app.donation_resource','SELECT') AND NOT has_table_privilege('authenticated','app.donation_resource','SELECT') AND NOT has_table_privilege('conflumix_app','app.donation_resource','DELETE')")is true,"Restricted grants retained");
var errors=await HavenResourceRules.References(c,tx,p with{CategoryId=category,LocalityId=locality,Attributes=new(){[Guid.NewGuid().ToString()]=JsonSerializer.SerializeToElement("injected")}},default,true);Check(errors.Keys.Any(key=>key=="attributes"||key.StartsWith("attributes.")),"Foreign category attribute rejected");
var food=(Guid)(await Scalar("SELECT id FROM ref.category WHERE mode='haven' AND name='Food and Essential Supplies'"))!;errors=await HavenResourceRules.References(c,tx,p with{CategoryId=food,LocalityId=locality},default,true);Check(errors.Keys.Any(x=>x.StartsWith("attributes.")),"Mandatory safety evidence required");
// Clone a public need into a controlled in-memory matching input. The real need is never edited.
var needText=await Scalar("SELECT to_jsonb(n)::text FROM app.donation_need n WHERE published_at IS NOT NULL AND status IN ('published','approved','matched','allocated') ORDER BY id LIMIT 1") as string??throw new Exception("One approved public need required for FK-only rollback fixture");var node=JsonNode.Parse(needText)!.AsObject();node["title"]="Laptop";node["description"]="Laptop for classroom learning";node["requester_user_id"]=Guid.NewGuid();node["category_id"]=haven;node["quantity_required"]=20;node["quantity_fulfilled"]=0;node["unit"]="items";node["locality_id"]=locality;node["attributes"]=new JsonObject();node["accepted_modes"]=new JsonArray("trove");node["acceptable_conditions"]=new JsonArray("brand_new_surplus");node["marketplace_requirements"]=JsonSerializer.SerializeToNode(new Dictionary<string,HavenMarketplaceRequirement>{{"trove",new(ParentCategoryId:category,CategoryId:category,Specifications:[new(ram,"min",["8 GB"])])}},JsonSerializerOptions.Web);
var evaluate=typeof(HavenNeedRules).Assembly.GetType("Conflumix.Api.HavenNativeMatching")!.GetMethod("Evaluate",BindingFlags.NonPublic|BindingFlags.Static)!;
async Task Evaluate(){var n=JsonSerializer.SerializeToElement(node);await(Task<List<Guid>>)evaluate.Invoke(null,new object[]{c,tx,n,CancellationToken.None})!;}
await Evaluate();Check(await Scalar($"SELECT EXISTS(SELECT 1 FROM app.donation_match WHERE resource_id='{id}' AND category_compatibility='compatible' AND potential_quantity=4 AND quantity_coverage='partial')")is true,"Explicit genuine category evidence, partial native match");
var notifications=(long)(await Scalar($"SELECT count(*) FROM app.notification WHERE entity_type='donation_match' AND entity_id IN(SELECT id FROM app.donation_match WHERE resource_id='{id}')"))!;await Evaluate();Check((long)(await Scalar($"SELECT count(*) FROM app.notification WHERE entity_type='donation_match' AND entity_id IN(SELECT id FROM app.donation_match WHERE resource_id='{id}')"))! == notifications&&notifications==1,"Notification deduplication");
await Exec($"UPDATE app.donation_resource SET attributes='{{}}',description='Usable laptop for learning',version=version+1 WHERE id='{id}'");await Evaluate();Check(await Scalar($"SELECT EXISTS(SELECT 1 FROM app.donation_match WHERE resource_id='{id}' AND category_compatibility='requires_review')")is true,"Missing mandatory evidence unconfirmed");
Check(await Scalar($"SELECT available_quantity=4 AND NOT EXISTS(SELECT 1 FROM app.donation_claim WHERE resource_id='{id}') AND NOT EXISTS(SELECT 1 FROM app.donation_allocation WHERE resource_id='{id}') FROM app.donation_resource WHERE id='{id}'")is true,"Matching never reserves or creates claims");
await tx.RollbackAsync();Console.WriteLine($"Resource rules + actual restricted-login database/native matching: {count} assertions passed; database transaction rolled back.");
