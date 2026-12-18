import type { Metadata } from "next";
import { OrganizationStudio } from "@/components/donations/organization-studio";

export const metadata:Metadata={title:"HAVEN Dashboard"};
export default function Page(){return <OrganizationStudio/>}
