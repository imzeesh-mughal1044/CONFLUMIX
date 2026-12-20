import {HavenNeedList} from "@/components/donations/haven-needs";
export default async function Page({searchParams}:{searchParams:Promise<{categoryId?:string|string[]}>}){
 const params=await searchParams;const categoryId=typeof params.categoryId==="string"?params.categoryId:"";
 return <HavenNeedList key={categoryId} initialCategory={categoryId}/>;
}
