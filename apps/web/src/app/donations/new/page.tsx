import {requireHavenDonor} from "@/lib/require-haven-donor";
import {HavenResourceEditor} from "@/components/donations/haven-resources";
export default async function Page(){await requireHavenDonor("/donations/new");return <HavenResourceEditor/>;}
