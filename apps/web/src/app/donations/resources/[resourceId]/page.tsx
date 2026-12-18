import {HavenResourceDetail} from "@/components/donations/haven-resources";
export const metadata={title:"HAVEN Donation Resource"};
export default async function Page({params}:{params:Promise<{resourceId:string}>}){return <HavenResourceDetail id={(await params).resourceId}/>;}
