import {getAuthClient} from "@/lib/auth";
import {withRequestDeadline} from "@/lib/request-deadline";
import {HavenApiError} from "./haven-organization";
import type { EntityIntelligence, AnalyticalValue } from "./marketplace-intelligence";
import type { ForgeDistribution } from "./forge-intelligence";
import type { TrendPoint } from "@/components/intelligence/intelligence-charts";
type Frequency={label:string;count:number};
type Series={points:TrendPoint[];heatmap:{day:number;hour:number;count:number|null}[]};
export type HavenIntelligenceEntity={id:string;title:string;categoryId:string;category:string;unit:string;status:string;priority:string|null;publishedAt:string|null;specifications:Record<string,unknown>|null;location:string|null;ageDays:number|null;engagement:EntityIntelligence;contributions:number;accepted:number;nativeAvailable:number|null;matchingPools:number|null;requested?:number|null;received?:number|null;allocated?:number|null;outstanding?:number|null;fulfillment?:AnalyticalValue;availabilityGap?:number|null;coverage?:AnalyticalValue|null;flow?:Frequency[];segmentation?:string;available?:number|null};
export type HavenIntelligence={role:"organization"|"resource";period:EntityIntelligence["period"];historyStartedAt:string;options:{id:string;title:string;categoryId:string;category:string;unit:string;locationId:string|null;location:string|null}[];
 audience:EntityIntelligence;trends:Record<string,Series>;sources:Record<string,Frequency[]>;saveMetrics:{status:string;reason:string};attribution:{status:string;reason:string};contributionViewRatio:AnalyticalValue;
 scope:{selected:number;publishedInPeriod:number;publicationComparison:{absolute:number;percentage:number|null};active:number;fullyReceived:number;eligibleNeeds:number;fullyReceivedRate:AnalyticalValue;definition:string};entities:HavenIntelligenceEntity[];
 quantities:{category:string;categoryId:string;unit:string;requested:number;received:number;allocated:number;outstanding:number;needs:number;fulfillment:AnalyticalValue}[];priority:Frequency[];
 categoryPriority:{rows:string[];columns:string[];values:number[][]};durations:{unresolvedAge:ForgeDistribution;publicationToFirstContribution:ForgeDistribution;allocationToReceipt:ForgeDistribution;fullFulfillment:{status:string;reason:string};firstAcceptance:{status:string;reason:string}};
 matching:{fresh:boolean;needsWithObservedMatches:number|null;needsWithoutObservedMatches:number|null;scores:ForgeDistribution;sources:(Frequency&{consentedPools:number})[];nativePools:number;attributedConversion:null;definition:string};
 contributions:{physicalQuantities:{category:string;categoryId:string;unit:string;source:string;submissions:number;proposed:number;accepted:number;received:number}[];submittedPhysical:number;acceptedPhysical:number;mechanisms:Frequency[];states:Frequency[];activity:Series;confirmedFinancialCount:number;confirmedFinancialMinor:number;financialDistribution:ForgeDistribution;financialMechanisms:(Frequency&{amountMinor:number})[];financialTrend:Series;confirmedSponsorshipCount:number;confirmedSponsorshipMinor:number;receipts:number;completedHandovers:number;receiptActivity:Series;definition:string};
 geography:{status:string;minimum:number;regions:{label:string;count:number;locationId:string}[]};geographyActivity:{contributions:{status:string;regions:{label:string;count:number;locationId:string}[]};receipts:{status:string;regions:{label:string;count:number;locationId:string}[]}}|null;relationship:{label:string;statistics:{status:string;count:number;value:number|null};minimum:number};insights:EntityIntelligence["insights"];quality:Record<string,number>;definitions:Record<string,string>};
export const getHavenIntelligence=(query:URLSearchParams,signal?:AbortSignal)=>withRequestDeadline(async requestSignal=>{
 const base=process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/,"");
 if(!base)throw new HavenApiError("HAVEN intelligence is not configured.");
 const {data,error}=await getAuthClient().auth.getSession();
 if(error||!data.session?.access_token)throw new HavenApiError("Sign in again to read your private HAVEN intelligence.",401);
 const response=await fetch(`${base}/api/haven/intelligence?${query}`,{signal:requestSignal,cache:"no-store",headers:{Authorization:`Bearer ${data.session.access_token}`}});
 if(!response.ok){const body=await response.json().catch(()=>({}));const retry=response.headers.get("Retry-After");throw new HavenApiError(`${body.detail??body.title??"HAVEN intelligence could not be loaded."}${retry&&/^\d+$/.test(retry)?` Retry after ${retry} seconds.`:""}`,response.status);}
 return response.json() as Promise<HavenIntelligence>;
},signal,30000);
