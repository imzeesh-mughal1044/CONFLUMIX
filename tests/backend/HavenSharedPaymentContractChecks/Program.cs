using System.Net;
using System.Text.Json;
using System.Text;
using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.WebUtilities;

// No credentials, network handler or database. Every provider call is intercepted here.
var transport=new FakeProvider();var cfg=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{
 ["Safepay:Environment"]="sandbox",["Safepay:ApiKey"]="sec_"+Guid.NewGuid(),["Safepay:SecretKey"]="synthetic-only",["Safepay:ReturnBaseUrl"]="http://localhost:3000"
}).Build();var provider=new SafepaySandboxClient(new HttpClient(transport),cfg);int checks=0;
void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
foreach(var mode in new[]{"trove","reuse","forge","haven"}){
 var id=Guid.NewGuid();var tracker=await provider.StartAsync(id,12345,mode,default);Check(transport.Amount==12345,"Exact minor amount");Check(transport.Metadata.GetProperty("source").GetString()=="hosted",mode+" required provider metadata source");
 Check(transport.Metadata.GetProperty("order_id").GetGuid()==id,mode+" subject uses supported provider reference");Check(transport.Metadata.EnumerateObject().Count()==2,mode+" no unsupported metadata keys");
 var url=new Uri(await provider.ResumeAsync(id,tracker,mode,default));Check(url.Host=="sandbox.api.getsafepay.com","Hosted provider destination");var query=QueryHelpers.ParseQuery(url.Query);Check(query["redirect_url"]==query["cancel_url"],"Cancel/return context stable");
 var expected=mode switch{"haven"=>$"/account/donations/contributions?verifyPayment={id}","forge"=>$"/dashboard/tasks/work/{id}?verifyPayment=1#payment","trove"=>$"/new-products/checkout/result/{id}",_=>$"/reuse/checkout/result/{id}"};Check(query["redirect_url"]=="http://localhost:3000"+expected,"Mode-isolated existing return contract");
 var result=await provider.FetchAsync(tracker,default);Check(result.State=="TRACKER_ENDED"&&result.AmountMinor==12345&&result.Currency=="PKR"&&result.Tracker==tracker,"Simulated reporter snapshot");
}
Console.WriteLine($"PASS {checks} shared payment transport/return contracts. All HTTP intercepted; no payment or database write.");
sealed class FakeProvider:HttpMessageHandler{
 public long Amount;public JsonElement Metadata;readonly string tracker="track_offline_contract";
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){
  if(request.RequestUri?.Host!="sandbox.api.getsafepay.com")throw new Exception("Unexpected destination");object body;
  if(request.RequestUri.AbsolutePath=="/order/payments/v3/"){using var data=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));Amount=data.RootElement.GetProperty("amount").GetInt64();Metadata=data.RootElement.GetProperty("metadata").Clone();if(Metadata.EnumerateObject().Any(p=>p.Name is not("source" or "order_id")))return new(HttpStatusCode.InternalServerError){Content=new StringContent("unsupported meta key")};body=new{data=new{tracker=new{token=tracker}}};}
  else if(request.RequestUri.AbsolutePath=="/client/passport/v1/token")body=new{data="synthetic-passport"};
  else if(request.RequestUri.AbsolutePath=="/reporter/api/v1/payments/"+tracker)body=new{data=new{state="TRACKER_ENDED",token=tracker,purchase_totals=new{quote_amount=new{amount=Amount,currency="PKR"}}}};
  else throw new Exception("Unexpected fake provider route");
  return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(body),Encoding.UTF8,"application/json")};
 }
}
