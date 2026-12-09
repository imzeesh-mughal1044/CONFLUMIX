import * as XLSX from "xlsx";
import { productCategories, getProductSubcategories } from "@/data/product-taxonomy";
import type { SellerSetup } from "@/types/seller-setup";
import type { ColumnMapping, ExportFilters, ImportField, ImportValidation, ParsedSheet } from "@/types/import-export";
import type { ListingFormData } from "@/types/product-listing";
import type { ManagedListing } from "@/types/listing-management";
import type { ProductCategory } from "@/types/products";

export const maxImportBytes = 5 * 1024 * 1024, maxImportRows = 500;
export const destinationFields: { value: ImportField; label: string; required: boolean }[] = [
  { value: "ignore", label: "Ignore column", required: false },
  { value: "title", label: "Product Name", required: true },
  { value: "sku", label: "SKU", required: false },
  { value: "description", label: "Description", required: false },
  { value: "category", label: "Parent Category", required: false },
  { value: "subcategory", label: "Subcategory", required: false },
  { value: "price", label: "Price", required: false },
  { value: "quantity", label: "Quantity", required: false },
  { value: "brand", label: "Brand", required: false },
];
const aliases: Record<string, ImportField> = {
  "product name": "title", product_name: "title", title: "title", sku: "sku", description: "description",
  category: "category", "parent category": "category", parent_category: "category", subcategory: "subcategory",
  price: "price", quantity: "quantity", stock: "quantity", brand: "brand",
};
const normalized = (value: string) => value.trim().toLowerCase().replace(/\s+/g, " ");
export function automaticMapping(headers: string[]): ColumnMapping {
  return Object.fromEntries(headers.map(header => [header, aliases[normalized(header)] ?? "ignore"]));
}
export async function parseProductFile(file: File): Promise<ParsedSheet> {
  const ext = file.name.split(".").pop()?.toLowerCase();
  if (ext !== "csv" && ext !== "xlsx") throw new Error("Choose a CSV or XLSX file.");
  if (!file.size) throw new Error("The selected file is empty.");
  if (file.size > maxImportBytes) throw new Error("Keep the import file at or below 5 MB.");
  let workbook: XLSX.WorkBook;
  try { workbook = XLSX.read(await file.arrayBuffer(), { type: "array", cellFormula: false, cellHTML: false }); }
  catch { throw new Error("The workbook could not be read. Check that it is a valid CSV or XLSX file."); }
  const sheetName = workbook.SheetNames[0];
  if (!sheetName) throw new Error("The workbook has no worksheet data.");
  const grid = XLSX.utils.sheet_to_json<(string | number | boolean)[]>(workbook.Sheets[sheetName],
    { header: 1, raw: false, defval: "" });
  if (grid.length < 2) throw new Error("Include a header row and at least one product row.");
  const headers = grid[0].map(cell => String(cell).trim());
  if (headers.some(header => !header)) throw new Error("Every uploaded column needs a heading.");
  if (new Set(headers.map(normalized)).size !== headers.length) throw new Error("Column headings must be unique.");
  const rows = grid.slice(1).filter(row => row.some(cell => String(cell).trim())).map(row =>
    Object.fromEntries(headers.map((header, index) => [header, String(row[index] ?? "").trim()])));
  if (!rows.length) throw new Error("No product rows were found.");
  if (rows.length > maxImportRows) throw new Error(`Import no more than ${maxImportRows} rows at a time.`);
  return { filename: file.name, format: ext, size: file.size, headers, rows };
}
export function validateImport(sheet: ParsedSheet, mapping: ColumnMapping,
  existing: ManagedListing[]): ImportValidation {
  const mapped = Object.values(mapping);
  if (!mapped.includes("title")) throw new Error("Map a Product Name column.");
  if (mapped.some((field, index) => field !== "ignore" && mapped.indexOf(field) !== index))
    throw new Error("Each destination field can only be mapped once.");
  const seenSkus = new Set<string>();
  const existingSkus = new Set(existing.map(item => item.sku?.toLowerCase()).filter(Boolean));
  const rows = sheet.rows.map((source, index) => {
    const value = (field: ImportField) => {
      const header = Object.keys(mapping).find(key => mapping[key] === field);
      return header ? source[header] ?? "" : "";
    };
    const categoryName = value("category"), category = categoryName as ProductCategory;
    const subcategory = value("subcategory"), sku = value("sku");
    const listing: ListingFormData = {
      title: value("title"), sku, description: value("description"),
      category: productCategories.includes(category) ? category : "", subcategory,
      price: value("price"), quantity: value("quantity"), images: [], tags: [], attributes: {}, variants: [],
      delivery: "", cancellation: "", returns: "", status: "draft",
    };
    const issues: { field: string; message: string }[] = [];
    if (!listing.title.trim() || listing.title.length > 100)
      issues.push({ field: "title", message: "Product name is required and must be at most 100 characters." });
    if (listing.description.length > 5000) issues.push({ field: "description", message: "Description exceeds 5,000 characters." });
    if (sku.length > 80) issues.push({ field: "sku", message: "SKU exceeds 80 characters." });
    if (listing.price && (!/^\d+(?:\.\d{1,2})?$/.test(listing.price) || Number(listing.price) > 999999999999.99))
      issues.push({ field: "price", message: "Price must be non-negative with at most two decimals." });
    if (listing.quantity && (!/^\d+$/.test(listing.quantity) || Number(listing.quantity) > 100000))
      issues.push({ field: "quantity", message: "Quantity must be a whole number from 0 to 100,000." });
    if (categoryName && !productCategories.includes(category))
      issues.push({ field: "category", message: "Use an approved TROVE parent category." });
    if (subcategory && (!categoryName || !getProductSubcategories(category).includes(subcategory as never)))
      issues.push({ field: "subcategory", message: "This subcategory does not belong to the selected parent category." });
    if (Object.values(source).some(cell => /^[=+@]/.test(cell)))
      issues.push({ field: "file", message: "Formula-like cell values are not accepted." });
    const duplicate = Boolean(sku && (existingSkus.has(sku.toLowerCase()) || seenSkus.has(sku.toLowerCase())));
    if (duplicate) issues.push({ field: "sku", message: "This SKU already exists in the store or file." });
    if (sku) seenSkus.add(sku.toLowerCase());
    return { rowNumber: index + 2, listing, source,
      status: duplicate ? "duplicate" as const : issues.length ? "invalid" as const : "valid" as const, issues };
  });
  return { rows, total: rows.length, valid: rows.filter(row => row.status === "valid").length,
    invalid: rows.filter(row => row.status === "invalid").length,
    duplicates: rows.filter(row => row.status === "duplicate").length,
    ready: rows.filter(row => row.status === "valid").length };
}
export function filterExport(records: ManagedListing[], filters: ExportFilters) {
  const query = filters.query.trim().toLowerCase();
  return records.filter(item => (filters.status === "all" || item.status === filters.status) &&
    (filters.category === "all" || item.category === filters.category) &&
    (!query || [item.title, item.sku, item.id, item.category, item.subcategory].some(field => field?.toLowerCase().includes(query))));
}
export function downloadTemplate(setup: SellerSetup) {
  const attributes = Array.from(new Set(setup.productCategories.flatMap(category => setup.selectedAttributes[category] ?? [])));
  const headers = ["Product Name", "SKU", "Description", "Parent Category", "Subcategory", "Price", "Quantity", "Brand",
    ...attributes.filter(item => item !== "Brand").map(item => `Attribute: ${item}`)];
  const sheet = XLSX.utils.aoa_to_sheet([headers]);
  const workbook = XLSX.utils.book_new();
  XLSX.utils.book_append_sheet(workbook, sheet, "Import Template");
  XLSX.writeFile(workbook, "conflumix-product-import-template.xlsx");
}
