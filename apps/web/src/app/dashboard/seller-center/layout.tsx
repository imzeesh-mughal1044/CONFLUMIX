import { SellerRouteGuard } from "@/components/seller/seller-route-guard";
import { SellerWorkspace } from "@/components/seller/seller-workspace";
export default function Layout({children}:{children:React.ReactNode}){return <SellerRouteGuard area="onboarding"><SellerWorkspace>{children}</SellerWorkspace></SellerRouteGuard>}
