import {HavenNeedDetail} from "@/components/donations/haven-needs";
import {havenNeedContext} from "@/services/haven-workspace";
export default async function Page({params,searchParams}:{params:Promise<{needId:string}>;searchParams:Promise<Record<string,string|string[]|undefined>>}){return <HavenNeedDetail needId={(await params).needId} contributor={havenNeedContext(await searchParams)}/>;}
