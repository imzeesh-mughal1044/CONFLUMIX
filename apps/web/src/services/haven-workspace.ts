export type ContributorWorkspace="trove"|"reuse"|"community"|"forge_publisher"|"forge_solver"|"donor";
export type HavenWorkspace=ContributorWorkspace|"organization";
export type HavenNeedContext={workspace:ContributorWorkspace;opportunityId?:string;listingId?:string};
// Navigation hints select only existing contributor routes; they never confer authorization.
export function havenNeedContext(query:Record<string,string|string[]|undefined>):HavenNeedContext|undefined {
 const workspace=query.workspace;
 if(workspace!=="trove"&&workspace!=="reuse"&&workspace!=="community"&&workspace!=="donor")return undefined;
 const id=(value:unknown)=>typeof value==="string"&&/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value)?value:undefined;
 return {workspace,opportunityId:id(query.opportunityId),listingId:id(query.listingId)};
}
export function havenNeedHref(needId:string,context:HavenNeedContext){const query=new URLSearchParams({workspace:context.workspace});if(context.opportunityId)query.set("opportunityId",context.opportunityId);if(context.listingId)query.set("listingId",context.listingId);return `/donations/needs/${needId}?${query}`;}
export function havenMatchedNeedsHref(context:HavenNeedContext){const query=new URLSearchParams({tab:"matched"});if(context.listingId)query.set("listingId",context.listingId);if(context.opportunityId)query.set("opportunity",context.opportunityId);return `${havenWorkspaceHome(context.workspace)}?${query}`;}
export const havenWorkspaceHome=(scope:HavenWorkspace)=>({trove:"/dashboard/new-products/haven",reuse:"/dashboard/reuse/haven",community:"/account/reuse/listings/haven",forge_publisher:"/dashboard/tasks/publisher/haven",forge_solver:"/dashboard/tasks/solver/haven",donor:"/account/donations/contributions",organization:"/dashboard/donations/contributions"})[scope];
export const havenScoped=(path:string,workspace:HavenWorkspace)=>{const [route,query]=path.split("?");const params=new URLSearchParams(query);params.set("workspace",workspace);return `${route}?${params}`;};
