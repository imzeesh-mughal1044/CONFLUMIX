using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Conflumix.Api;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

// Real application middleware + actual JWT authentication over loopback HTTP.
// Authority persistence is a synthetic file fixture, NOT PostgreSQL verification.
using var key=RSA.Create(2048);using var wrongKey=RSA.Create(2048);
var signing=new RsaSecurityKey(key){KeyId="isolated-fixture"};
var other=new RsaSecurityKey(wrongKey){KeyId="other-fixture"};
const string issuer="https://fixture.invalid/auth/v1",audience="authenticated";
var subject=Guid.NewGuid();var foreign=Guid.NewGuid();var first=Guid.NewGuid();var second=Guid.NewGuid();
var path=Path.Combine(Path.GetTempPath(),"conflumix-c07-synthetic-"+Guid.NewGuid().ToString("N")+".json");
var checks=0;var handler=new JwtSecurityTokenHandler();var clock=new FixtureClock();
var options=new SessionRevocationOptions{Enabled=true,DeadlineMilliseconds=300};
var authority=new FixtureAuthority(path);authority.Add(subject,first);authority.Add(subject,second);
var effects=0;WebApplication? app=null;HttpClient? client=null;
void Check(bool ok,string label){if(!ok)throw new Exception(label);Interlocked.Increment(ref checks);}
string Token(Guid? who=null,Guid? session=null,DateTime? expires=null,SecurityKey? signingKey=null,string? iss=null,string? aud=null,bool omitSession=false)=>handler.WriteToken(new JwtSecurityToken(
 iss??issuer,aud??audience,new[]{new Claim("sub",(who??subject).ToString()),new Claim("role","authenticated")}
 .Concat(omitSession?[]:new[]{new Claim("session_id",(session??first).ToString())}),
 DateTime.UtcNow.AddMinutes(-5),expires??DateTime.UtcNow.AddMinutes(20),new SigningCredentials(signingKey??signing,SecurityAlgorithms.RsaSha256)));
async Task Start(){
 var builder=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName="Testing"});
 builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:0");
 builder.Services.AddSingleton<ISessionAuthority>(authority);builder.Services.AddSingleton<TimeProvider>(clock);
 builder.Services.AddSingleton<IOptions<SessionRevocationOptions>>(Options.Create(options));
 builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>{
  o.MapInboundClaims=false;o.TokenValidationParameters=SupabaseJwtPolicy.Create(issuer,audience);o.TokenValidationParameters.IssuerSigningKey=signing;
 });builder.Services.AddAuthorization();
 app=builder.Build();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.UseMiddleware<ImmediateSessionRevocationMiddleware>();
 app.MapGet("/public",()=>Results.Ok()).AllowAnonymous();
 app.MapGet("/ordinary",()=>Results.Ok()).RequireAuthorization();
 app.MapGet("/protected",()=>Results.Ok()).RequireAuthorization().WithMetadata(new ImmediateSessionRequired());
 app.MapPost("/protected-write",()=>{Interlocked.Increment(ref effects);return Results.Ok();}).RequireAuthorization().WithMetadata(new ImmediateSessionRequired());
 app.MapPost("/fixture-self-revoke",(Guid target,Guid session,ClaimsPrincipal principal)=>{
  if(principal.FindFirst("sub")?.Value!=target.ToString()||principal.FindFirst("session_id")?.Value!=session.ToString())return Results.Forbid();
  authority.Revoke(target,session);return Results.Ok();
 }).RequireAuthorization().WithMetadata(new ImmediateSessionRequired());
 await app.StartAsync();var address=app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
 client=new HttpClient{BaseAddress=new Uri(address),Timeout=TimeSpan.FromSeconds(5)};
}
async Task Stop(){client?.Dispose();if(app is not null){await app.StopAsync();await app.DisposeAsync();}}
async Task<int> Request(string? token,string route="/protected",bool post=false){
 using var request=new HttpRequestMessage(post?HttpMethod.Post:HttpMethod.Get,route);
 if(token is not null)request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
 using var response=await client!.SendAsync(request);
 if(route.StartsWith("/protected")&&response.StatusCode is HttpStatusCode.OK or HttpStatusCode.ServiceUnavailable)
  Check(response.Headers.CacheControl?.NoStore==true,"Sensitive response no-store");
 return (int)response.StatusCode;
}
try{
 var actorProtocolAssertions=await ActorProtocolTests.RunAsync();
 var independent=Guid.NewGuid();authority.Add(foreign,independent);
 await Start();var one=Token();var two=Token(session:second);var independentToken=Token(who:foreign,session:independent);
 Check(await Request(null)==401,"Anonymous rejected by actual authentication");
 Check(await Request(one)==200,"Valid unrevoked session admitted");
 Check(await Request(Token(signingKey:other))==401,"Invalid signature rejected");
 Check(await Request(Token(iss:"https://wrong.invalid"))==401,"Wrong issuer rejected");
 Check(await Request(Token(aud:"wrong"))==401,"Wrong audience rejected");
 Check(await Request(Token(expires:DateTime.UtcNow.AddMinutes(-2)))==401,"Expired JWT rejected");
 Check(await Request(Token(omitSession:true))==401,"Missing verified session ID denied");
 Check(await Request(Token(who:foreign))==401,"Session/subject mismatch denied");
 Check(await Request(one,$"/fixture-self-revoke?target={foreign}&session={first}",true)==403,"Foreign revocation denied");
 Check(await Request(one,$"/fixture-self-revoke?target={subject}&session={second}",true)==403,"Other session cannot be selected by self-logout");
 Check(await Request(one,$"/fixture-self-revoke?target={subject}&session={first}",true)==200,"Current-session synthetic logout committed");
 Check(await Request(one)==401,"Otherwise valid revoked JWT rejected by middleware");
 Check(await Request(one,"/protected-write",true)==401&&effects==0,"Revoked request cannot reach protected operation");
 Check(await Request(two)==200,"Independent second session survives");
 Check(await Request(independentToken)==200,"Different account unaffected by current-session denial");
 var mixed=await Task.WhenAll(Enumerable.Range(0,12).Select(i=>Request(i%2==0?two:independentToken)));
 Check(mixed.All(code=>code==200),"Concurrent independent accounts admitted without shared identity state");
 Check(await Request(one,"/public")==200,"Public route remains public");
 Check(await Request(one,"/ordinary")==200,"Unmarked route is explicitly outside this pilot");
 var before=authority.Calls;await Request(two);await Request(two);
 Check(authority.Calls-before==2,"No positive cross-request cache");
 // Restart fixture host and authority reader; only synthetic identifiers persisted.
 await Stop();authority=new FixtureAuthority(path);await Start();
 Check(await Request(one)==401&&await Request(two)==200,"Revocation survives host/store reader restart");
 authority.Cutoff(subject,DateTimeOffset.UtcNow);
 Check(await Request(two)==401,"Account cutoff rejects independently valid second session");
 Check(await Request(Token(session:second))==401,"Fresh JWT iat cannot evade old session cutoff");
 var newer=Guid.NewGuid();authority.Add(subject,newer,DateTimeOffset.UtcNow.AddSeconds(1));var current=Token(session:newer);
 Check(await Request(current)==200,"Post-cutoff new session admitted");
 authority.Unavailable=true;Check(await Request(current)==503,"Authority outage fails closed");
 Check(await Request(null,"/public")==200,"Authority outage does not deny public routes");authority.Unavailable=false;
 Check(await Request(current)==200,"Authority recovery does not use cached failure");
 options.Enabled=false;Check(await Request(current)==503,"Marked route cannot silently run with disabled guard");options.Enabled=true;
 authority.Hang=true;Check(await Request(current)==503,"Uncooperative authority bounded by middleware deadline");authority.Hang=false;
 authority.ExpiredDenials.Add(newer);authority.Save();
 Check(await Request(current)==401,"Nominal expired denial does not revive active provider session");authority.ExpiredDenials.Clear();authority.Save();
 authority.InactiveSubjects.Add(subject);Check(await Request(current)==401,"Inactive account denied independently of JWT");authority.InactiveSubjects.Clear();
 // Decision snapshot is the documented admission boundary. Earlier admitted
 // work may finish; every query started after the denial commit must reject.
 authority.PauseSession=newer;var running=Request(current);await authority.ReadStarted.Task.WaitAsync(TimeSpan.FromSeconds(3));
 authority.Revoke(subject,newer);authority.Continue.TrySetResult();
 Check(await running==200,"Already admitted request follows documented in-flight semantics");
 var answers=await Task.WhenAll(Enumerable.Range(0,10).Select(_=>Request(current)));
 Check(answers.All(c=>c==401),"All post-commit concurrent requests rejected");
 // Expiry is checked independently of JWT clock-skew tolerance.
 var final=Guid.NewGuid();authority.Add(foreign,final);var expiring=Token(who:foreign,session:final);
 clock.Offset=TimeSpan.FromDays(2);Check(await Request(expiring)==401,"Middleware rejects access expiry despite JWT clock-skew window");clock.Offset=TimeSpan.Zero;
 var timings=new Dictionary<string,object>();
 foreach(var route in new[]{"/ordinary","/protected"}){
  var values=new List<double>();before=authority.Calls;
  for(var i=0;i<50;i++){var watch=Stopwatch.StartNew();Check(await Request(expiring,route)==200,"Benchmark valid response");values.Add(watch.Elapsed.TotalMilliseconds);}
  values.Sort();timings[route]=new{samples=50,medianMs=(values[24]+values[25])/2,p95Ms=values[47],authorityCalls=authority.Calls-before};
 }
 var result=new{assertions=checks,actorProtocolAssertions,loopbackFixtureLatency=timings,scope="Actual production middleware/JWT pipeline with file-persisted synthetic authority; ADO protocol tests use recording doubles. No genuine provider session, database, RLS, production performance or global activation claim."};
 var output=args.FirstOrDefault();if(output is not null)await File.WriteAllTextAsync(output,JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
 Console.WriteLine(JsonSerializer.Serialize(result));
}finally{await Stop();File.Delete(path);}

sealed class FixtureClock:TimeProvider{public TimeSpan Offset;public override DateTimeOffset GetUtcNow()=>DateTimeOffset.UtcNow+Offset;}
sealed record FixtureSession(Guid Subject,Guid Id,DateTimeOffset Created);
sealed record FixtureState(List<FixtureSession> Sessions,HashSet<Guid> Revoked,Dictionary<Guid,DateTimeOffset> Cutoffs,HashSet<Guid> ExpiredDenials);
sealed class FixtureAuthority:ISessionAuthority{
 readonly string path;readonly object sync=new();readonly FixtureState state;
 public int Calls;public bool Unavailable,Hang;public Guid? PauseSession;
 public TaskCompletionSource ReadStarted=new(TaskCreationOptions.RunContinuationsAsynchronously),Continue=new(TaskCreationOptions.RunContinuationsAsynchronously);
 public HashSet<Guid> InactiveSubjects=new();public HashSet<Guid> ExpiredDenials=>state.ExpiredDenials;
 public FixtureAuthority(string p){path=p;state=File.Exists(p)?JsonSerializer.Deserialize<FixtureState>(File.ReadAllText(p))!:new([],[],[],[]);}
 public void Add(Guid subject,Guid id,DateTimeOffset? created=null){lock(sync){state.Sessions.Add(new(subject,id,created??DateTimeOffset.UtcNow.AddMinutes(-5)));Save();}}
 public void Revoke(Guid subject,Guid id){lock(sync){if(state.Sessions.Any(s=>s.Subject==subject&&s.Id==id))state.Revoked.Add(id);Save();}}
 public void Cutoff(Guid subject,DateTimeOffset cutoff){lock(sync){state.Cutoffs[subject]=cutoff;Save();}}
 public void Save()=>File.WriteAllText(path,JsonSerializer.Serialize(state));
 public async Task<bool> ActiveAsync(VerifiedSession session,CancellationToken ct){
  Interlocked.Increment(ref Calls);ct.ThrowIfCancellationRequested();if(Unavailable)throw new IOException("Synthetic unavailable authority");
  if(Hang)await new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously).Task;
  bool active;lock(sync){var s=state.Sessions.SingleOrDefault(s=>s.Id==session.SessionId&&s.Subject==session.Subject);
   active=s is not null&&!state.Revoked.Contains(s.Id)&&!state.ExpiredDenials.Contains(s.Id)&&!InactiveSubjects.Contains(s.Subject)&&(!state.Cutoffs.TryGetValue(s.Subject,out var cutoff)||s.Created>cutoff);}
  if(PauseSession==session.SessionId){PauseSession=null;ReadStarted.TrySetResult();await Continue.Task.WaitAsync(ct);}
  return active;
 }
}
