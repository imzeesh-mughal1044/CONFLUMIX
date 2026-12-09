import { getBrowserClient } from "@/lib/supabase/client";
import type { ColumnMapping, ImportValidation, ParsedSheet } from "@/types/import-export";

export interface ImportQuality {
  rows: number;
  columns: number;
  duplicateCount: number;
  validPercentage: number;
  invalidPercentage: number;
  missingByColumn: { column: string; count: number; percentage: number }[];
  missingMatrix: number[][];
  columnNames: string[];
  typeErrors: { column: string; count: number }[];
  analyticalImputation: { column: string; method: string; proposedValue: number; missingBefore: number; missingAfterAnalyticalOnly: number; observedCount: number }[];
}

export async function analyzeImportQuality(sheet: ParsedSheet, mapping: ColumnMapping, validation: ImportValidation): Promise<ImportQuality> {
  const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "");
  if (!base) throw new Error("The analytics gateway is not configured.");
  const { data, error } = await getBrowserClient().auth.getSession();
  if (error || !data.session?.access_token) throw new Error("Sign in to analyse the import.");
  const identifierColumn = sheet.headers.find((header) => mapping[header] === "sku") ?? null;
  const response = await fetch(`${base}/api/seller/trove/import-quality`, {
    method: "POST",
    headers: { "Content-Type": "application/json", Authorization: `Bearer ${data.session.access_token}` },
    body: JSON.stringify({ rows: sheet.rows, identifierColumn, validationStatuses: validation.rows.map((row) => row.status),
      numericColumns: sheet.headers.filter(header => mapping[header] === "price" || mapping[header] === "quantity") }),
    cache: "no-store",
  });
  if (!response.ok) throw new Error("Dataset quality analysis is unavailable; validation results remain visible.");
  return response.json() as Promise<ImportQuality>;
}
