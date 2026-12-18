import {requireHavenDonor} from "@/lib/require-haven-donor";
import {HavenResourceTransfer} from "@/components/donations/haven-resource-management";
export default async function Page(){await requireHavenDonor("/dashboard/donations/import-export");return <HavenResourceTransfer/>;}
