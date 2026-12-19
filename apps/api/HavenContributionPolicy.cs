namespace Conflumix.Api;

public sealed record HavenContributionRate(decimal Minimum,decimal Recommended,decimal Maximum);
public sealed record HavenContributionAmount(string PolicyVersion,string Mechanism,long BasisMinor,decimal Percentage,long AmountMinor,string BasisDefinition);

/// <summary>Approved voluntary percentages. Rates are loaded from the private authoritative policy table and exposed by the API.</summary>
public static class HavenContributionPolicy
{
 public const string Version="2026-12-19";
 public static bool ValidPercentage(HavenContributionRate rate,decimal percentage)=>
  percentage==decimal.Round(percentage,2)&&(percentage==0||percentage>=rate.Minimum&&percentage<=rate.Maximum);
 public static bool ValidMoney(decimal amount)=>amount>0&&amount<=999999999.99m&&amount==decimal.Round(amount,2);
 public static long Minor(decimal amount){if(!ValidMoney(amount))throw new ArgumentOutOfRangeException(nameof(amount));return checked(decimal.ToInt64(amount*100m));}
 public static HavenContributionAmount Calculate(string mechanism,HavenContributionRate rate,long basisMinor,decimal percentage,string basisDefinition){
  if(!ValidPercentage(rate,percentage)||basisMinor<=0||basisMinor>99999999999L||string.IsNullOrWhiteSpace(basisDefinition))throw new ArgumentException("Invalid contribution percentage or authoritative basis.");
  // Minor-unit arithmetic, round half away from zero. Compensation/revenue is never reduced.
  var amount=checked(decimal.ToInt64(decimal.Round(basisMinor*percentage/100m,0,MidpointRounding.AwayFromZero)));
  return new(Version,mechanism,basisMinor,percentage,amount,basisDefinition);
 }
 public static bool ValidQuantity(decimal quantity)=>quantity>0&&quantity<=999999999.999m&&quantity==decimal.Round(quantity,3);
 public static decimal Unallocated(decimal required,decimal received,decimal reserved)=>Math.Max(0,required-received-reserved);
 public static bool CanApprove(decimal proposed,decimal requested,decimal available,decimal remaining)=>ValidQuantity(proposed)&&proposed<=requested&&proposed<=available&&proposed<=remaining;
 public static bool CanReview(string direction,Guid actor,Guid sourceOwner,Guid organizationOwner)=>direction switch{
  "resource_claim"=>actor==sourceOwner&&actor!=organizationOwner,
  "donor_offer"=>actor==organizationOwner&&actor!=sourceOwner,_=>false};
 public static string? Next(string status,string operation)=> (status,operation) switch{
  ("pending","approve")=>"approved",("pending","reject")=>"rejected",("pending","withdraw")=>"withdrawn",
  ("pending","cancel")=>"cancelled",("approved","cancel")=>"cancelled",_=>null};
}
