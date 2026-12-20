import {importedAttributeValue} from "./attribute-contract";
import * as XLSX from "xlsx";
import { getAuthClient } from "@/lib/auth";
import { getCategoryConfiguration } from "@/services/category-configuration";
import type { ColumnMapping, ImportValidation } from "@/types/import-export";
import type { TaxonomyCategory } from "@/types/category-configuration";

const apiBase = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";
export type TransferImportRow = { rowNumber: number; title: string; description: string; price: number | null;
  quantity: number | null; sku: string | null; categoryId: string | null;
  attributes: { standardAttributeId: string | null; customAttributeId: string | null; value: unknown }[] };
export type TransferImportRequest = { operationId: string; rows: TransferImportRow[];
  imputeMissingPrice: boolean; imputeMissingQuantity: boolean };
export type TransferPreview = { operationId: string; ready: number; invalid: number; duplicates: number;
  rows: { rowNumber: number; status: "valid" | "invalid" | "duplicate"; issues: string[] }[];
  imputation: { field: string; method: string; value: number; filledCount: number }[] };
export type TransferResult = { operationId: string; alreadyExecuted: boolean; createdIds?: string[];
  skipped?: { rowNumber: number; issues: string[] }[]; status: string };

async function authFetch(path: string, init: RequestInit = {}) {
  if (!apiBase) throw new Error("The product service is not configured.");
  const { data } = await getAuthClient().auth.getSession();
  if (!data.session?.access_token) throw new Error("Sign in to manage TROVE products.");
  const response = await fetch(`${apiBase}/api/seller/trove/transfers${path}`, {
    ...init, cache: "no-store", headers: { Authorization: `Bearer ${data.session.access_token}`,
      ...(init.body ? { "Content-Type": "application/json" } : {}), ...init.headers },
  });
  if (!response.ok) {
    let message = `The transfer request failed (HTTP ${response.status}).`;
    try { const body = await response.json() as { error?: string; detail?: string; title?: string };
      message = body.error || body.detail || body.title || message; } catch { /* Keep status. */ }
    throw new Error(message);
  }
  return response;
}

function flatten(categories: TaxonomyCategory[]): TaxonomyCategory[] {
  return categories.flatMap(category => [category, ...flatten(category.children)]);
}

export async function prepareTransferImport(validation: ImportValidation, mapping: ColumnMapping, operationId: string,
  imputeMissingPrice = false, imputeMissingQuantity = false): Promise<TransferImportRequest> {
  const config = await getCategoryConfiguration();
  const categories = flatten(config.taxonomy);
  return { operationId, imputeMissingPrice, imputeMissingQuantity,
    rows: validation.rows.filter(row => row.status === "valid").map(row => {
    const listing = row.listing;
    const categoryName = listing.subcategory || listing.category;
    const category = categories.find(item => item.name.toLowerCase() === categoryName.toLowerCase() &&
      config.configuration.categoryIds.includes(item.id));
    if (categoryName && !category) throw new Error(`Category "${categoryName}" is not enabled for this store.`);
    const family = category ? [category, ...categories.filter(item => item.id === category.parentId)] : [];
    const definitions = [...family.flatMap(item => item.attributes.map(definition => ({
      ...definition, source: definition.source,
    }))), ...config.configuration.customAttributes.filter(definition =>
      family.some(item => item.id === definition.categoryId)).map(definition => ({
      ...definition, source: "seller" as const,
    }))];
    const attributes = Object.entries(mapping).flatMap(([header, field]) => {
      const raw = row.source[header]?.trim();
      if (!raw || (field !== "brand" && !field.startsWith("attribute:"))) return [];
      const definition = field === "brand" ? definitions.find(item => item.label.toLowerCase() === "brand") :
        definitions.find(item => item.id === field.slice("attribute:".length));
      if (!definition) return []; // This optional field does not apply to this row's category.
      const value: unknown = definition.validation?.typed?importedAttributeValue(definition,raw):definition.dataType === "number" ? Number.isFinite(Number(raw)) ? Number(raw) : raw :
        definition.dataType === "boolean" ? raw.toLowerCase() === "true" ? true : raw.toLowerCase() === "false" ? false : raw :
          definition.dataType === "multi_choice" ? raw.split(",").map(part => part.trim()).filter(Boolean) : raw;
      return [{ standardAttributeId: definition.source === "seller" ? null : definition.id,
        customAttributeId: definition.source === "seller" ? definition.id : null, value }];
    });
    return { rowNumber: row.rowNumber, title: listing.title, description: listing.description,
      price: listing.price.trim() ? Number(listing.price) : null,
      quantity: listing.quantity.trim() ? Number(listing.quantity) : null,
      sku: listing.sku.trim() || null, categoryId: category?.id ?? null, attributes };
  }) };
}

export async function previewTransferImport(request: TransferImportRequest) {
  const response = await authFetch("/imports/preview", { method: "POST", body: JSON.stringify(request) });
  return response.json() as Promise<TransferPreview>;
}

export async function executeTransferImport(request: TransferImportRequest) {
  const response = await authFetch("/imports/execute", { method: "POST", body: JSON.stringify(request) });
  return response.json() as Promise<TransferResult>;
}

export async function downloadServerExport(format: "csv" | "xlsx", filters: { status: string; search: string }) {
  const query = new URLSearchParams();
  if (filters.status !== "all") query.set("status", filters.status === "active" ? "published" : filters.status);
  if (filters.search.trim()) query.set("search", filters.search.trim());
  const response = await authFetch(`/exports/products.csv?${query}`);
  const csv = await response.text();
  if (format === "xlsx") {
    const workbook = XLSX.read(csv, { type: "string", cellFormula: false, cellHTML: false });
    XLSX.writeFile(workbook, `trove-products-${new Date().toISOString().slice(0, 10)}.xlsx`);
    return;
  }
  const link = document.createElement("a");
  const url = URL.createObjectURL(new Blob([csv], { type: "text/csv;charset=utf-8" }));
  link.href = url;
  link.download = `trove-products-${new Date().toISOString().slice(0, 10)}.csv`;
  link.click();
  setTimeout(() => URL.revokeObjectURL(url), 0);
}
