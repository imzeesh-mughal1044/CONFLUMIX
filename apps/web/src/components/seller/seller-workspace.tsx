import { SellerSidebar } from "@/components/seller/seller-sidebar";

export function SellerWorkspace({ children }: { children: React.ReactNode }) {
  return <div className="seller-workspace"><SellerSidebar/><div className="seller-workspace__content">{children}</div></div>;
}
