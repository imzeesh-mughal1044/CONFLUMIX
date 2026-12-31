using Conflumix.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

var checks=0;
void Check(bool passed,string name){if(!passed)throw new Exception(name);checks++;}
Check(HavenMatchingFreshness.FreshSql=="SELECT EXISTS(SELECT 1 FROM app.haven_matching_state WHERE completed_at>now()-interval '2 minutes')","Exact prior snapshot-age predicate preserved");
Check(HavenMatchingFreshness.MaximumAgeSeconds==120,"No freshness-window increase");
foreach(var ready in new[]{false,true}){
 var context=new DefaultHttpContext();var result=(ProblemHttpResult)HavenMatchingFreshness.Unavailable(context,ready);
 Check(result.StatusCode==503,"No stale success or fabricated results");
 Check((string?)result.ProblemDetails.Extensions["errorCode"]==(ready?"matching_evaluation_stale":"matching_evaluation_not_ready"),"Machine-readable failure classification");
 Check((int?)result.ProblemDetails.Extensions["maximumAgeSeconds"]==120,"Public maximum is unchanged");
 Check(context.Response.Headers.RetryAfter=="2","Bounded retry guidance");
 Check(context.Response.Headers.CacheControl=="private,no-store","Failures cannot enter a shared cache");
}
Console.WriteLine($"PASS: {checks} matching-freshness contract assertions; no database mutation or evaluation.");
