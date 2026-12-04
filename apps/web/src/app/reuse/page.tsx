import type { Metadata } from "next";
import { ReuseLanding } from "@/components/reuse/reuse-landing";

export const metadata: Metadata = { title: "RELAY", description: "Give Products Another Life in the CONFLUMIX Pre-Owned Marketplace." };

export default function ReusePage() { return <ReuseLanding/>; }
