import {requireHavenDonor} from "@/lib/require-haven-donor";
import {HavenResourceEditor} from "@/components/donations/haven-resources";
export default async function Page({params}:{params:Promise<{resourceId:string}>}){const {resourceId}=await params;await requireHavenDonor(`/donations/${resourceId}/edit`);return <HavenResourceEditor resourceId={resourceId}/>;}
