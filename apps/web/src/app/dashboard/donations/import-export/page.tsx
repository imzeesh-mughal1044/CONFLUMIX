import type { Metadata } from "next";
import { DonationImportExport } from "@/components/donations/donation-import-export";

export const metadata:Metadata={title:"HAVEN Import and Export"};
export default function Page(){return <DonationImportExport/>}
