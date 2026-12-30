import { getAuthClient } from "@/lib/auth";
import { SellerApiError } from "@/lib/seller-api";
import type {
  CategoryAttribute,
  CategoryConfigurationResponse,
  SaveCategoryConfigurationInput,
} from "@/types/category-configuration";

const apiBaseUrl = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";

async function request<T>(mode: "trove" | "reuse", path = "", init: RequestInit = {}): Promise<T> {
  if (!apiBaseUrl) throw new Error("The category service is not configured.");
  const { data, error } = await getAuthClient().auth.getSession();
  if (error || !data.session?.access_token) throw new Error("Sign in to manage seller categories.");
  let response: Response;
  try {
    response = await fetch(`${apiBaseUrl}/api/seller/${mode}/categories${path}`, {
      ...init,
      cache: "no-store",
      headers: {
        Accept: "application/json",
        Authorization: `Bearer ${data.session.access_token}`,
        ...(init.body ? { "Content-Type": "application/json" } : {}),
        ...init.headers,
      },
    });
  } catch {
    throw new Error("The category service could not be reached. Your saved configuration was not changed.");
  }
  if (!response.ok) {
    let detail = "";
    try {
      const body = await response.json() as { error?: string; detail?: string };
      detail = body.error || body.detail || "";
    } catch { /* Keep the status authoritative. */ }
    throw new SellerApiError(detail || "The category request could not be completed.", response.status);
  }
  return await response.json() as T;
}

export const getCategoryConfiguration = (mode: "trove" | "reuse" = "trove") => request<CategoryConfigurationResponse>(mode);
export const getCategoryConfigurationStatus = (mode: "trove" | "reuse" = "trove") =>
  request<{configuration:Pick<CategoryConfigurationResponse["configuration"],"version"|"completedAt">}>(mode,"/status");
export const getEffectiveReuseAttributes = (categoryId: string) =>
  request<CategoryAttribute[]>("reuse", `/effective/${encodeURIComponent(categoryId)}`);

export const saveCategoryConfiguration = (input: SaveCategoryConfigurationInput, mode: "trove" | "reuse" = "trove") =>
  request<{ version: number; completedAt: string | null; updatedAt: string }>(mode, "/configuration", {
    method: "PUT",
    body: JSON.stringify(input),
  });
