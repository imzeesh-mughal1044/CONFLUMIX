"use client";
import { usePathname } from "next/navigation";
import { SellerSidebar } from "@/components/seller/seller-sidebar";

export function SellerWorkspace({ children, marketplace = "trove" }: { children: React.ReactNode; marketplace?: "trove" | "reuse" }) {
  const pathname = usePathname();
  const mode = pathname.includes("/seller-center/reuse/") ? "reuse" : marketplace;
  return <div className={`seller-workspace seller-workspace--${mode}`}><SellerSidebar marketplace={mode}/><div className="seller-workspace__content">{children}</div></div>;
}
