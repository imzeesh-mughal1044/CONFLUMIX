import {requireHavenDonor} from "@/lib/require-haven-donor";
import {HavenResourceBrowser} from "@/components/donations/haven-resources";
export default async function Page(){await requireHavenDonor("/account/donations");return <HavenResourceBrowser owner/>;}
