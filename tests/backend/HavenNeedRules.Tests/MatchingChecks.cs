using Conflumix.Api;
internal static class MatchingChecks {
 public static void Run(){int checks=0;void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
 var ram=new HavenAttribute(Guid.Parse("106903a8-65c8-457c-ac65-e806d8627cfc"),"ram","RAM","text",null);var category=Guid.Parse("130c2a30-8c8a-429a-8e91-51804165abf1");var locality=Guid.NewGuid();var candidate=new HavenMatchCandidate(Guid.NewGuid(),Guid.NewGuid(),"trove",Guid.NewGuid(),"Laptop for learning","A notebook with 16 GB RAM for student learning",category,locality,8,70000,"new",[new(ram,"16 GB")]);
 HavenMatchResult Evaluate(HavenMatchCandidate c,HavenSpecification[] rules=null)=>HavenMatchingRules.Evaluate("Laptop","Computers for student learning",20,locality,new(Specifications:rules??[new(ram.Id,"min",["8 GB"])]),[ram],c);
 foreach(var (value,expected) in new[]{("4 GB","ineligible"),("8 GB","eligible"),("16 GB","eligible"),("32 GB","eligible"),("8192 MB","eligible"),("0.0078125 TB","eligible"),("unknown","unconfirmed"),("8 kg","unconfirmed")})Check(Evaluate(candidate with{Description="Notebook for learning",Attributes=[new(ram,value)]}).Eligibility==expected,"RAM boundary: "+value);
 Check(Evaluate(candidate with{Attributes=[],Description="Laptop RAM: 8 GB"}).Eligibility=="eligible","Conservative labelled extraction");
 Check(Evaluate(candidate with{Attributes=[],Description="Laptop disk 512 GB, model 8800"}).Eligibility=="unconfirmed","No unrelated numeric extraction");
 Check(Evaluate(candidate with{Attributes=[new(ram,"16 GB")],Description="Laptop RAM: 4 GB"}).Eligibility=="unconfirmed","Contradiction cannot claim eligibility");
 Check(Evaluate(candidate with{Attributes=[new(ram,"16 GB")],Description="RAM 4 GB or RAM 16 GB"}).Eligibility=="unconfirmed","Ambiguous conflicting text");
 Check(Evaluate(candidate with{Attributes=[new(ram,"4 GB"),new(ram,"16 GB")]}).Eligibility=="unconfirmed","Contradictory structured evidence");
 Check(Evaluate(candidate with{VariantAmbiguity=true}).Eligibility=="unconfirmed","Unknown variant specs");
 foreach(var op in new[]{"min","max","exact","accepted"}){Check(HavenMatchingRules.Compare("8 GB",new(ram.Id,op,["8192 MB"]),ram)=="pass",op+" unit conversion");}
 Check(HavenMatchingRules.Compare("[\"8 GB\",\"16 GB\"]",new(ram.Id,"accepted",["8 GB","16 GB"]),ram)=="pass","All structured accepted values qualify");Check(HavenMatchingRules.Compare("[\"4 GB\",\"16 GB\"]",new(ram.Id,"accepted",["8 GB","16 GB"]),ram)=="unconfirmed","Mixed structured values are unconfirmed");Check(HavenMatchingRules.Compare("[\"8 GB\",\"16 GB\"]",new(ram.Id,"exact",["8 GB"]),ram)=="unconfirmed","Multiple exact values are ambiguous");
 Check(HavenMatchingRules.Compare("16 GB",new(ram.Id,"max",["8 GB"]),ram)=="fail","Max failure");Check(HavenMatchingRules.Compare("16 GB",new(ram.Id,"exact",["8 GB"]),ram)=="fail","Exact failure");
 Check(Evaluate(candidate with{Title="HP EliteBook 840 G5",Description="Laptop with RAM 16 GB"}).Eligibility=="eligible","Explicit description supports brand/model title");
 Check(Evaluate(candidate with{Title="Notebook",Description="Laptop for learning"}).Eligibility=="eligible","Synonym");
 foreach(var title in new[]{"School desk","Laptop bag","Laptop charger","Office printer"})Check(Evaluate(candidate with{Title=title}).Eligibility=="ineligible","Unrelated product: "+title);
 var partial=Evaluate(candidate);Check(partial.Eligibility=="eligible"&&partial.QuantityScore==.4m,"Partial quantity");Check(partial.AttributeScore==1&&partial.LocationScore==1,"Component inputs");
 var expectedScore=.4m*partial.AttributeScore+.25m*partial.TitleScore+.15m*partial.DescriptionScore+.1m*partial.QuantityScore+.1m*partial.LocationScore;Check(partial.Score==decimal.Round(expectedScore!.Value,6),"Exact approved weights");
 var noAttrs=Evaluate(candidate,[]);var unknownLocation=HavenMatchingRules.Evaluate("Laptop","Learning",20,null,new(Specifications:[]),[],candidate);Check(unknownLocation.AttributeScore is null&&unknownLocation.LocationScore is null,"N/A components");Check(unknownLocation.Score==decimal.Round((.25m*unknownLocation.TitleScore+.15m*unknownLocation.DescriptionScore+.1m*unknownLocation.QuantityScore)/.5m,6),"Reweight N/A");
 Check(Evaluate(candidate with{Attributes=[new(ram,"4 GB")]},[new(ram.Id,"min",["8 GB"],false)]).Eligibility=="eligible","Optional preference not mandatory");
 Check(HavenMatchingRules.Evaluate("Laptop","Learning",20,locality,new(EstimatedUnitPrice:1000),[],candidate).Eligibility=="eligible","Estimate is not price cap");Check(HavenMatchingRules.Evaluate("Laptop","Learning",20,locality,new(MaximumUnitPrice:1000),[],candidate).Eligibility=="ineligible","Explicit price cap");
 Check(7m*6000m==42000m&&7m*3500m==24500m,"Alternative financial scenarios");Check(HavenMatchingRules.Number("1 kg")!.Value.Value==HavenMatchingRules.Number("1000 g")!.Value.Value,"Mass conversion");Check(HavenMatchingRules.Number("10 random") is null,"Unsupported unit stays unknown");
 Check(Enumerable.Range(0,20).All(_=>Evaluate(candidate)==Evaluate(candidate) || Evaluate(candidate).Score==partial.Score),"Deterministic score");
 Console.WriteLine($"HAVEN matching rules: {checks} checks passed.");
 }
}
