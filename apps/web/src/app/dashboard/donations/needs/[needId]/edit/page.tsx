import {HavenNeedForm} from "@/components/donations/haven-need-form";
export default async function Page({params}:{params:Promise<{needId:string}>}){return <HavenNeedForm needId={(await params).needId}/>;}
