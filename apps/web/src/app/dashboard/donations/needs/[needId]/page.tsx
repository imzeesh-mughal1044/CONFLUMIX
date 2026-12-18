import {HavenNeedDetail} from "@/components/donations/haven-needs";
export default async function Page({params}:{params:Promise<{needId:string}>}){return <HavenNeedDetail needId={(await params).needId} owner/>;}
