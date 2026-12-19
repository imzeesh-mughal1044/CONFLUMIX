import {HavenContribute} from "@/components/donations/haven-contribute";
export const metadata={title:"Contribute with HAVEN"};
export default async function Page({searchParams}:{searchParams:Promise<{needId?:string;mechanism?:string;sourceId?:string}>}){const params=await searchParams;return <HavenContribute initialNeed={params.needId} initialMechanism={params.mechanism} initialSource={params.sourceId}/>;}
