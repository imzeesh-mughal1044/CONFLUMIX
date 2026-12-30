"use client";

import { usePathname, useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { readAuthProfile, readAuthSession } from "@/lib/auth";
import { getActiveSellerMarketplaces, getSellerDraft } from "@/lib/seller-api";
import { getCategoryConfigurationStatus } from "@/services/category-configuration";

async function retryOnce<T>(read: () => Promise<T>): Promise<T> {
  try { return await read(); }
  catch { await new Promise((resolve) => setTimeout(resolve, 600)); return read(); }
}

export function SellerRouteGuard({
  children,
  area,
}: {
  children: React.ReactNode;
  area: "onboarding" | "management";
}) {
  const pathname = usePathname(),
    [initialPathname] = useState(pathname),
    router = useRouter(),
    [allowed, setAllowed] = useState(false),
    [error, setError] = useState(false),
    [retry, setRetry] = useState(0);
  useEffect(() => {
    let active = true;
    void readAuthSession().then(async (session) => {
      if (!active) return;
      if (!session) {
        router.replace(`/auth/login?next=${encodeURIComponent(initialPathname)}`);
        return;
      }
      if (
        process.env.NODE_ENV === "development" &&
        initialPathname.endsWith("/test-data")
      ) {
        setAllowed(true);
        return;
      }
      // The setup page loads the account's authoritative draft from the API.
      // The legacy browser-local onboarding record is not created by the new flow.
      if (initialPathname.endsWith("/seller-center/setup")) {
        setAllowed(true);
        return;
      }
      let profile;
      let draft;
      let activeModes: Array<"trove" | "reuse">;
      try {
        [profile, draft, activeModes] = await Promise.all([
          retryOnce(readAuthProfile), retryOnce(getSellerDraft), retryOnce(getActiveSellerMarketplaces),
        ]);
      } catch {
        if (active) setError(true);
        return;
      }
      if (!active) return;
      const access = profile?.sellerAccess;
      const reuseRoute = initialPathname.includes("/reuse");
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
          const categoryConfiguration = await retryOnce(() => getCategoryConfigurationStatus(reuseRoute ? "reuse" : "trove"));
          if (!categoryConfiguration.configuration.completedAt) {
            router.replace(reuseRoute ? "/dashboard/seller-center/reuse/categories" : "/dashboard/seller-center/new-products/categories");
            return;
          }
        } catch {
          if (active) setError(true);
          return;
        }
      }
      setError(false);
      setAllowed(true);
    });
    return () => {
      active = false;
    };
  }, [area, initialPathname, retry, router]);
  return allowed ? (
    <>{children}</>
  ) : error ? (
    <div className="route-loading" role="alert">Seller access could not be checked. <button type="button" onClick={() => { setError(false); setAllowed(false); setRetry((value) => value + 1); }}>Try again</button></div>
  ) : (
    <div className="route-loading" role="status">
      Checking seller access…
    </div>
  );
}
