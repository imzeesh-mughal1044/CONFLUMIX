import {attributeCaption} from "./attribute-contract";
// Presentation only. Eligibility and every numeric matching result remain server-owned.
export type HavenSpec={label:string;value:unknown;unit?:string|null};
export type HavenComparison={attributeId?:string;label:string;rule:string;state:string;evidence:string;mandatory:boolean};
export const isInternalId=(value:string)=>/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value);
const names:Record<string,string>={intent:"Awaiting payment",pending_payment:"Payment pending",reconciliation_required:"Payment verification required",payment_failed:"Payment not completed",sandbox_confirmed:"Sandbox payment confirmed",trove:"TROVE",reuse:"RELAY",haven:"HAVEN",community:"Community RELAY",professional:"Professional RELAY",new:"New",good:"Good",fair:"Fair",like_new:"Like new",pre_owned:"Pre-owned",brand_new_surplus:"New surplus",good_functional:"Good, functional",minor_repair_needed:"Minor repair needed",needs_repair:"Needs repair",undecided:"Not yet reviewed",interested:"Interested",declined:"Declined",eligible:"Requirements satisfied",unconfirmed:"Needs confirmation",physical_donation:"Physical donation",sponsored_purchase:"Sponsored purchase",direct_money:"Monetary contribution",trove_seller:"TROVE sale contribution",reuse_seller:"RELAY sale contribution",forge_publisher:"FORGE publisher contribution",forge_solver:"FORGE solver contribution",pending:"Awaiting review",approved:"Approved",cancelled:"Cancelled",withdrawn:"Withdrawn",rejected:"Declined",active:"Published",available:"Available",limited:"Limited availability",reserved:"Reserved",received:"Received",fulfilled:"Fulfilled",not_applicable:"Not applicable",pickup:"Collection",delivery:"Delivery",meetup:"Agreed meeting place",unverified:"Not independently verified"};
export function havenLabel(value:string){return names[value]??value.replace(/([a-z])([A-Z])/g,"$1 $2").replaceAll("_"," ").replace(/^\w/,c=>c.toUpperCase());}
export function havenValue(value:unknown):string {
 if(value===null||value===undefined||value==="")return "Not provided";
 if(typeof value==="boolean")return value?"Yes":"No";
 if(typeof value==="string"){if(value in names)return names[value];if(isInternalId(value))return "Recorded reference — see listing details";if(/^[\[{]/.test(value.trim())){try{const parsed:unknown=JSON.parse(value);if(parsed&&typeof parsed==="object")return havenValue(parsed);}catch{ /* Keep genuine descriptive text. */ }}}
 if(Array.isArray(value))return value.map(havenValue).join(", ")||"Not provided";
 if(typeof value==="object"&&"unit" in value&&typeof value.unit==="string")return attributeCaption(value as Parameters<typeof attributeCaption>[0]);
 if(typeof value==="object")return Object.entries(value).filter(([key])=>!isInternalId(key)&&!/(?:^id$|Id$|_id$)/.test(key)).map(([key,v])=>`${havenLabel(key)}: ${havenValue(v)}`).join(" · ")||"Additional details are unavailable";
 return String(value);
}
export function readableRequirement(rule:string){const trimmed=rule.trim();const match=/^(min|max|eq|exact|accepted|in|contains|range|any)\s*(.*)$/i.exec(trimmed);if(!match)return trimmed||"See the published need";const [,operator,value]=match;return ({min:`At least ${value}`,max:`At most ${value}`,eq:`Exactly ${value}`,exact:`Exactly ${value}`,accepted:`Accepted: ${value}`,in:`One of: ${value}`,contains:`Includes ${value}`,range:`Within ${value}`,any:"No specific restriction"} as Record<string,string>)[operator.toLowerCase()];}
export function safeSpecificationLabel(label:string,index=0){return !label||isInternalId(label)?`Additional specification ${index+1}`:havenLabel(label);}
export function displaySpecifications(attributes:Record<string,unknown>|HavenSpec[],metadata:{id:string;label:string;unit?:string|null}[]=[]):HavenSpec[]{
 const rows=Array.isArray(attributes)?attributes:Object.entries(attributes).map(([key,value],index)=>{const field=metadata.find(f=>f.id===key);return{label:field?.label??safeSpecificationLabel(key,index),value,unit:field?.unit};});
 const priority=["brand","model name","model","processor","processor generation","ram","storage capacity","storage type","screen size","display size","graphics card","keyboard layout"];
 return rows.map((row,index)=>({...row,label:safeSpecificationLabel(row.label,index)})).sort((a,b)=>{const rank=(label:string)=>{const i=priority.indexOf(label.toLowerCase());return i<0?priority.length:i;};return rank(a.label)-rank(b.label);});
}
export function valueWithUnit(spec:HavenSpec){const value=havenValue(spec.value);return spec.unit&&(typeof spec.value==="number"||typeof spec.value==="string"&&/^\d+(?:\.\d+)?$/.test(spec.value))?`${value} ${spec.unit}`:value;}
export function quantityExplanation(available:number,remaining:number|null|undefined,unit="items"){
 if(remaining==null)return `${available.toLocaleString()} ${unit} currently available. Check the need for its current remaining requirement.`;
 if(remaining<=0)return "No unallocated requirement is currently available. Check the latest need before contributing.";
 return available<remaining?`This resource can cover part of the remaining need: ${available.toLocaleString()} of ${remaining.toLocaleString()} ${unit}.`:`Available stock can cover the remaining ${remaining.toLocaleString()} ${unit}.`;
}
export function friendlyMatchReasons(reasons:string[]){return [...new Set(reasons.flatMap(reason=>{
 if(/^Partial stock:/i.test(reason))return [];
 if(reason==="Product terms overlap")return ["Product details correspond to the organizational need."];
 if(reason==="Potential opportunity only; no donation or reservation")return ["No donation or stock reservation has been made."];
 if(reason==="Estimate is not a price cap"||reason==="No price estimate used")return [];
 if(reason==="No shared product term")return ["The product description does not establish that this is the resource requested by the organization."];
 if(/mandatory/i.test(reason)&&/missing|ambiguous|unconfirmed/i.test(reason))return ["Some required specifications need confirmation before a contribution can proceed."];
 return isInternalId(reason)||/^[ATDQL] \d/.test(reason)?[]:[reason];
 }))];}
