import type { ProductQuery } from "@/types/products";
import {publicGeographicParams} from "./geographic-query";
import type {
  BrowseAnalytics,
  ProductAnalytics,
} from "@/types/trove-analytics";

const apiBase = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";
async function request<T>(path: string): Promise<T | null> {
  if (!apiBase) return null;
  try {
    const response = await fetch(`${apiBase}${path}`, {
      headers: { Accept: "application/json" },
      cache: "no-store",
    });
    return response.ok ? ((await response.json()) as T) : null;
  } catch {
    return null;
  }
}
export function getBrowseAnalytics(query: ProductQuery) {
  const params = new URLSearchParams();
  Object.entries(query).forEach(([key, value]) => {
    if (value !== undefined && key !== "sort") params.set(key, String(value));
  });
  return request<BrowseAnalytics>(
    `/api/analytics/trove/browse?${publicGeographicParams(params)}`,
  );
}
export function getProductAnalytics(identifier: string) {
  return request<ProductAnalytics>(
    `/api/analytics/trove/products/${encodeURIComponent(identifier)}`,
  );
}
