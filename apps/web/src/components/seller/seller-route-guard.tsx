"use client";

import { usePathname, useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { readAuthProfile, readAuthSession } from "@/lib/auth";
import { getActiveSellerMarketplaces, getSellerDraft } from "@/lib/seller-api";
import { getCategoryConfiguration } from "@/services/category-configuration";

export function SellerRouteGuard({
  children,
  area,
}: {
  children: React.ReactNode;
  area: "onboarding" | "management";
}) {
  const pathname = usePathname(),
    router = useRouter(),
    [allowed, setAllowed] = useState(false);
  useEffect(() => {
    let active = true;
    void readAuthSession().then(async (session) => {
      if (!active) return;
      if (!session) {
        router.replace(`/auth/login?next=${encodeURIComponent(pathname)}`);
        return;
      }
      if (
        process.env.NODE_ENV === "development" &&
        pathname.endsWith("/test-data")
      ) {
        setAllowed(true);
        return;
      }
      // The setup page loads the account's authoritative draft from the API.
      // The legacy browser-local onboarding record is not created by the new flow.
      if (pathname.endsWith("/seller-center/setup")) {
        setAllowed(true);
        return;
      }
      let profile;
      let draft;
      let activeModes: Array<"trove" | "reuse">;
      try {
        [profile, draft, activeModes] = await Promise.all([readAuthProfile(), getSellerDraft(), getActiveSellerMarketplaces()]);
      } catch {
        router.replace("/become-a-seller");
        return;
      }
      if (!active) return;
      const access = profile?.sellerAccess;
      const reuseRoute = pathname.includes("/reuse");
      const hasIntent = activeModes.includes(reuseRoute ? "reuse" : "trove") || (reuseRoute
        ? draft?.intent === "reuse" || draft?.intent === "both"
        : draft?.intent === "trove" || draft?.intent === "both");
      if (!draft || !hasIntent) {
        router.replace("/become-a-seller");
        return;
      }
      if (draft.status !== "submitted" || !access?.hasSellerWorkspace) {
        router.replace("/dashboard/seller-center/setup");
        return;
      }
      if (!activeModes.includes(reuseRoute ? "reuse" : "trove")) {
        router.replace("/become-a-seller");
        return;
      }
      if (area === "management") {
        try {
          const categoryConfiguration = await getCategoryConfiguration(reuseRoute ? "reuse" : "trove");
          if (!categoryConfiguration.configuration.completedAt) {
            router.replace(reuseRoute ? "/dashboard/seller-center/reuse/categories" : "/dashboard/seller-center/new-products/categories");
            return;
          }
        } catch {
          router.replace(reuseRoute ? "/dashboard/seller-center/reuse/categories" : "/dashboard/seller-center/new-products/categories");
          return;
        }
      }
      setAllowed(true);
    });
    return () => {
      active = false;
    };
  }, [area, pathname, router]);
  return allowed ? (
    <>{children}</>
  ) : (
    <div className="route-loading" role="status">
      Checking seller access…
    </div>
  );
}
