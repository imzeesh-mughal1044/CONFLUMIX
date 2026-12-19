using Conflumix.Api;
int count=0;void Check(bool value,string label){if(!value)throw new Exception(label);count++;}
var policies=new Dictionary<string,HavenContributionRate>{{"trove_seller",new(1,2,3)},{"reuse_seller",new(.5m,1,2)},{"forge_publisher",new(1,4,5)},{"forge_solver",new(1,3,5)}};
foreach(var (mechanism,rate) in policies){
 foreach(var value in new[]{0m,rate.Minimum,rate.Recommended,rate.Maximum})Check(HavenContributionPolicy.ValidPercentage(rate,value),mechanism+" approved/zero rate");
 foreach(var value in new[]{-.01m,rate.Minimum-.01m,rate.Maximum+.01m,rate.Minimum+.001m})Check(!HavenContributionPolicy.ValidPercentage(rate,value),mechanism+" invalid rate");
 var zero=HavenContributionPolicy.Calculate(mechanism,rate,500000,0,"Proposed voluntary basis; no deduction");Check(zero.AmountMinor==0&&zero.BasisMinor==500000,"Zero changes no compensation");
}
Check(HavenContributionPolicy.ValidPercentage(policies["trove_seller"],2.25m),"TROVE decimal percentage accepted");
Check(HavenContributionPolicy.Calculate("trove_seller",policies["trove_seller"],500000,2.25m,"Independent completed reference").AmountMinor==11250,"TROVE decimal reference amount is exact");
var publisher=HavenContributionPolicy.Calculate("forge_publisher",policies["forge_publisher"],500000,4,"Final agreed compensation; separate voluntary payment");Check(publisher.AmountMinor==20000&&publisher.BasisMinor==500000,"5000 plus independent 200; compensation unchanged");
var solver=HavenContributionPolicy.Calculate("forge_solver",policies["forge_solver"],500000,3,"Completed compensation reference, not received income");Check(solver.AmountMinor==15000&&solver.BasisMinor==500000,"5000 reference yields independent 150 without deduction");
Check(HavenContributionPolicy.Calculate("reuse_seller",policies["reuse_seller"],101,.5m,"Proposed net merchandise basis").AmountMinor==1,"Half-paisa rounds away from zero");
Check(HavenContributionPolicy.Minor(1.01m)==101,"Exact minor units");
foreach(var amount in new[]{0m,-1m,.001m,1000000000m})Check(!HavenContributionPolicy.ValidMoney(amount),"Invalid money");
foreach(var quantity in new[]{0m,-1m,.0001m,1000000000m})Check(!HavenContributionPolicy.ValidQuantity(quantity),"Invalid quantity");
Check(HavenContributionPolicy.Unallocated(20,0,17)==3,"Three donors share one need denominator");
Check(HavenContributionPolicy.CanApprove(3,8,4,3),"Valid partial approval");
Check(!HavenContributionPolicy.CanApprove(4,8,4,3),"Need over-allocation blocked");Check(!HavenContributionPolicy.CanApprove(5,8,4,20),"Source over-allocation blocked");Check(!HavenContributionPolicy.CanApprove(9,8,20,20),"Approval exceeds offer blocked");
var donor=Guid.NewGuid();var owner=Guid.NewGuid();var stranger=Guid.NewGuid();
Check(HavenContributionPolicy.CanReview("resource_claim",donor,donor,owner),"Resource owner reviews claim");Check(!HavenContributionPolicy.CanReview("resource_claim",owner,donor,owner),"Claimant cannot self-approve");Check(HavenContributionPolicy.CanReview("donor_offer",owner,donor,owner),"Organization reviews offer");Check(!HavenContributionPolicy.CanReview("donor_offer",donor,donor,owner),"Donor cannot self-approve");Check(!HavenContributionPolicy.CanReview("donor_offer",stranger,donor,owner),"No third-party review");
Check(HavenContributionPolicy.Next("approved","cancel")=="cancelled","Pre-handover cancellation");Check(HavenContributionPolicy.Next("cancelled","cancel")is null,"No repeated release transition");Check(HavenContributionPolicy.Next("pending","receive")is null,"BE-DON-09 receipt cannot be fabricated");
Console.WriteLine($"HAVEN contribution policy: {count} assertions passed.");
