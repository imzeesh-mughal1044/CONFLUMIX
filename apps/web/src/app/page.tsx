import type { Metadata } from "next";
import { HomePage } from "@/components/public/home-page";

export const metadata: Metadata = { title: "Local exchange, connected", description: "Explore TROVE, RELAY, FORGE, and HAVEN through one connected local marketplace." };
export default async function Home({searchParams}:{searchParams:Promise<Record<string,string|string[]|undefined>>}) {
  // Resolve request scope before rendering the hero, rather than hiding the
  // entire page behind a client search-parameter Suspense boundary.
  const params=await searchParams;
  return <HomePage locationId={typeof params.locationId==="string"?params.locationId:undefined}
    locality={typeof params.location==="string"?params.location:""}/>;
}
