using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Conflumix.Api;
internal static class StorageCleanup {
 public static async Task Run(){
  using var m=JsonDocument.Parse(File.ReadAllText(".tmp/haven-g2-live.json"));var root=m.RootElement;var prefix=root.GetProperty("prefix").GetString()!;if(!prefix.StartsWith("HAVEN G2 acceptance ",StringComparison.Ordinal))throw new Exception("Only current test fixtures allowed");
  var docs=root.GetProperty("documents").EnumerateArray().Select(x=>x.GetProperty("id").GetGuid()).Distinct().ToArray();var needs=root.GetProperty("needs").EnumerateArray().Select(x=>x.GetProperty("id").GetGuid()).Distinct().ToArray();
  var config=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").Build();if(config["Supabase:Url"]?.TrimEnd('/')!="https://ddjwwkhvtcmuwkjjukbk.supabase.co")throw new Exception("Unexpected storage project");
  HttpRequestMessage Request(HttpMethod method,string path){if(!ForgePrivateStorage.ValidObjectPath(path))throw new Exception("Invalid fixture object path");var request=new HttpRequestMessage(method,config["Supabase:Url"]!.TrimEnd('/')+"/storage/v1/object/haven-need-documents/"+path);var key=config["Supabase:SecretKey"]!;request.Headers.Add("apikey",key);if(!key.StartsWith("sb_secret_",StringComparison.Ordinal))request.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",key);return request;}
  await using var c=new NpgsqlConnection(config.GetConnectionString("Conflumix"));await c.OpenAsync();await using var q=new NpgsqlCommand("SELECT d.object_path,d.id FROM app.haven_need_document d JOIN app.donation_need n ON n.id=d.need_id WHERE d.id=ANY(@docs) AND n.id=ANY(@needs) AND n.title LIKE @prefix",c);q.Parameters.AddWithValue("docs",docs);q.Parameters.AddWithValue("needs",needs);q.Parameters.AddWithValue("prefix",prefix+"%");
  // Documents have owner RLS: resolve only the exact labelled fixture's current actor.
  // Base rows are private before actor context, so derive the fixture owner from its guarded organization identity.
  var org=root.GetProperty("createdOrganizations")[0].GetProperty("id").GetGuid();
  await using(var set=new NpgsqlCommand("SELECT set_config('app.haven_actor',(SELECT created_by::text FROM app.organization WHERE id=@org AND name LIKE @prefix),false)",c)){set.Parameters.AddWithValue("org",org);set.Parameters.AddWithValue("prefix",prefix+"%");await set.ExecuteScalarAsync();}
  var rows=new List<(string Path,Guid Id)>();await using(var reader=await q.ExecuteReaderAsync())while(await reader.ReadAsync())rows.Add((reader.GetString(0),reader.GetGuid(1)));if(rows.Count!=docs.Length)throw new Exception("Cleanup metadata guard mismatch");
  using var http=new HttpClient{Timeout=TimeSpan.FromSeconds(30)};
  foreach(var row in rows){if(!row.Path.EndsWith("/"+row.Id.ToString("D"),StringComparison.Ordinal))throw new Exception("Object identity mismatch");using var remove=Request(HttpMethod.Delete,row.Path);if(remove is null)throw new Exception("Private storage unavailable");using var removed=await http.SendAsync(remove);if(!removed.IsSuccessStatusCode)throw new Exception("Storage cleanup failed");using var read=Request(HttpMethod.Get,row.Path);using var absent=await http.SendAsync(read!);if((int)absent.StatusCode is not(400 or 404))throw new Exception("Object still present");}
  Console.WriteLine($"Guarded private Storage cleanup: {rows.Count} exact test objects removed and absence verified; no secret displayed.");
 }
}
