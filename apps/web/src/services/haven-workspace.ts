export type ContributorWorkspace="trove"|"reuse"|"community"|"forge_publisher"|"forge_solver"|"donor";
export type HavenWorkspace=ContributorWorkspace|"organization";
export const havenWorkspaceHome=(scope:HavenWorkspace)=>({trove:"/dashboard/new-products/haven",reuse:"/dashboard/reuse/haven",community:"/account/reuse/listings/haven",forge_publisher:"/dashboard/tasks/publisher/haven",forge_solver:"/dashboard/tasks/solver/haven",donor:"/account/donations/contributions",organization:"/dashboard/donations/contributions"})[scope];
export const havenScoped=(path:string,workspace:HavenWorkspace)=>{const [route,query]=path.split("?");const params=new URLSearchParams(query);params.set("workspace",workspace);return `${route}?${params}`;};
