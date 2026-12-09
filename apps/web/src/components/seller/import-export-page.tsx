"use client";

import Link from "next/link";
import { useEffect, useRef, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { readAuthSession } from "@/lib/auth";
import { automaticMapping, destinationFields, downloadTemplate, parseProductFile, validateImport } from "@/services/import-export";
import { analyzeImportQuality, type ImportQuality } from "@/services/import-quality";
import { listAllOwnedProducts, type ApiProduct } from "@/services/product-api";
import { downloadServerExport, executeTransferImport, prepareTransferImport, previewTransferImport,
  type TransferImportRequest, type TransferPreview } from "@/services/trove-transfer";
import { readSellerSetup } from "@/services/seller-setup";
import { getCategoryConfiguration } from "@/services/category-configuration";
import type { ColumnMapping, ImportField, ImportValidation, ParsedSheet } from "@/types/import-export";
import type { SellerSetup } from "@/types/seller-setup";

export function ImportExportPage() {
  const fileRef = useRef<HTMLInputElement>(null), dialogRef = useRef<HTMLDialogElement>(null);
  const [authorized, setAuthorized] = useState<boolean | null>(null);
  const [setup, setSetup] = useState<SellerSetup | null>(null);
  const [products, setProducts] = useState<ApiProduct[]>([]);
  const [attributeChoices, setAttributeChoices] = useState<{ id: string; label: string }[]>([]);
  const [sheet, setSheet] = useState<ParsedSheet | null>(null);
  const [mapping, setMapping] = useState<ColumnMapping>({});
  const [validation, setValidation] = useState<ImportValidation | null>(null);
  const [quality, setQuality] = useState<ImportQuality | null>(null);
  const [qualityError, setQualityError] = useState("");
  const [prepared, setPrepared] = useState<TransferImportRequest | null>(null);
  const [preview, setPreview] = useState<TransferPreview | null>(null);
  const [result, setResult] = useState<{ created: number; skipped: number; status: string } | null>(null);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [format, setFormat] = useState<"csv" | "xlsx">("csv");
  const [imputePrice, setImputePrice] = useState(false);
  const [imputeQuantity, setImputeQuantity] = useState(false);
  const [exportStatus, setExportStatus] = useState("all");
  const [exportSearch, setExportSearch] = useState("");

  useEffect(() => {
    void readAuthSession().then(session => {
      setAuthorized(Boolean(session));
      if (session) void listAllOwnedProducts().then(setProducts).catch(() => setError("Store products could not be loaded. Try again before importing."));
      if (session) void getCategoryConfiguration().then(config => {
        const flatten = (items: typeof config.taxonomy): typeof config.taxonomy => items.flatMap(item => [item, ...flatten(item.children)]);
        const choices = [...flatten(config.taxonomy).flatMap(item => item.attributes.filter(attribute => attribute.dataType !== "date" && attribute.dataType !== "dimension").map(attribute => ({ id: attribute.id, label: attribute.label }))),
          ...config.configuration.customAttributes.map(attribute => ({ id: attribute.id, label: attribute.label }))];
        setAttributeChoices(Array.from(new Map(choices.map(choice => [choice.id, choice])).values()).sort((a, b) => a.label.localeCompare(b.label)));
      }).catch(() => setAttributeChoices([]));
    });
    queueMicrotask(() => setSetup(readSellerSetup()));
  }, []);

  async function choose(file?: File) {
    if (!file) return;
    setBusy(true); setError(""); setResult(null); setPreview(null); setPrepared(null); setValidation(null); setQuality(null);
    setImputePrice(false); setImputeQuantity(false);
    try {
      const parsed = await parseProductFile(file);
      setSheet(parsed); setMapping(automaticMapping(parsed.headers));
    } catch (cause) { setSheet(null); setError(cause instanceof Error ? cause.message : "The file could not be processed."); }
    finally { setBusy(false); }
  }

  async function validate() {
    if (!sheet || !setup) return;
    setBusy(true); setError(""); setQuality(null); setQualityError(""); setPreview(null);
    try {
      const existing = products.map(product => ({
        id: product.id, slug: product.id, title: product.title, sku: product.sku ?? undefined,
        category: "Uncategorized" as const, price: product.price ?? 0, quantity: product.quantity ?? 0,
        status: product.status === "published" ? "active" as const : "draft" as const,
        image: "", seller: "", source: "catalogue" as const,
      }));
      const checked = validateImport(sheet, mapping, existing);
      setValidation(checked);
      const operationId = prepared?.operationId ?? crypto.randomUUID();
      const localRejected = checked.rows.filter(row => row.status !== "valid").map(row => ({
        rowNumber: row.rowNumber, status: row.status, issues: row.issues.map(issue => issue.message),
      }));
      if (checked.ready) {
        const request = await prepareTransferImport(checked, mapping, operationId, imputePrice, imputeQuantity);
        setPrepared(request);
        const serverPreview = await previewTransferImport(request);
        setPreview({ ...serverPreview, invalid: serverPreview.invalid + checked.invalid,
          duplicates: serverPreview.duplicates + checked.duplicates,
          rows: [...serverPreview.rows, ...localRejected].sort((a, b) => a.rowNumber - b.rowNumber) });
      } else {
        setPrepared(null);
        setPreview({ operationId, ready: 0, invalid: checked.invalid, duplicates: checked.duplicates, rows: localRejected, imputation: [] });
      }
      try { setQuality(await analyzeImportQuality(sheet, mapping, checked)); }
      catch (cause) { setQualityError(cause instanceof Error ? cause.message : "Dataset quality analysis is unavailable."); }
    } catch (cause) { setError(cause instanceof Error ? cause.message : "Validation could not be completed."); }
    finally { setBusy(false); }
  }

  async function confirmImport() {
    if (!prepared || !preview?.ready) return;
    setBusy(true); setError("");
    try {
      const outcome = await executeTransferImport(prepared);
      setResult({ created: outcome.createdIds?.length ?? 0, skipped: outcome.skipped?.length ?? 0, status: outcome.status });
      setProducts(await listAllOwnedProducts());
      dialogRef.current?.close();
    } catch (cause) { setError(cause instanceof Error ? cause.message : "Import failed. The same operation can be retried safely."); }
    finally { setBusy(false); }
  }

  async function exportProducts() {
    setBusy(true); setError("");
    try { await downloadServerExport(format, { status: exportStatus, search: exportSearch }); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Export failed."); }
    finally { setBusy(false); }
  }

  if (authorized === null || setup === null) return <PublicShell><main className="transfer-page page-container"><p role="status">Loading import and export tools…</p></main></PublicShell>;
  if (!authorized) return <PublicShell><main className="store-state page-container"><h1>Sign in to import or export products.</h1><Link className="button button--primary" href="/auth/login?next=/dashboard/new-products/import-export">Sign in</Link></main></PublicShell>;

  return <PublicShell><main className="transfer-page page-container">
    <header className="transfer-header"><div><Link className="management-back" href="/dashboard/new-products/products">← Manage products</Link>
      <p className="section-kicker">TROVE · New Product Marketplace</p><h1>Import & Export Products</h1>
      <p>Bring products into your store as private drafts, or download your store records.</p></div></header>
    {error && <p className="transfer-error" role="alert">{error}</p>}
    <div className="transfer-layout">
      <section className="transfer-panel" aria-labelledby="import-title">
        <p className="section-kicker">Import products</p><h2 id="import-title">Create private drafts</h2>
        <div className="transfer-guidance"><h3>Before importing</h3><ul>
          <li>Product Name is the only required import field. Leave unknown values blank.</li>
          <li>Map optional marketplace columns to enabled typed attributes, or leave them ignored.</li>
          <li>CSV and XLSX files can contain up to 500 rows and must be 5 MB or smaller.</li>
          <li>Duplicate SKUs and invalid rows are excluded after server validation.</li>
          <li>Imported drafts need their missing details, images and quality checks before publication.</li>
        </ul><button type="button" onClick={() => downloadTemplate(setup)}>Download XLSX template</button></div>
        <div className="upload-zone" onDragOver={event => event.preventDefault()} onDrop={event => { event.preventDefault(); void choose(event.dataTransfer.files[0]); }}>
          <input ref={fileRef} type="file" accept=".csv,.xlsx,text/csv,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" onChange={event => void choose(event.target.files?.[0])}/>
          <strong>Drop a CSV or XLSX file here</strong><span>or select a file from your device</span>
          <button className="button button--secondary" type="button" disabled={busy} onClick={() => fileRef.current?.click()}>Select file</button>
        </div>
        {sheet && <><div className="file-summary"><div><strong>{sheet.filename}</strong><span>{sheet.rows.length} rows · {(sheet.size / 1024).toFixed(1)} KB</span></div>
          <button type="button" onClick={() => { setSheet(null); setPreview(null); setPrepared(null); setValidation(null); if (fileRef.current) fileRef.current.value = ""; }}>Cancel file</button></div>
          <section className="mapping-section"><h3>Confirm column mapping</h3><div>{sheet.headers.map(header =>
            <label key={header}><span><strong>{header}</strong><small>Example: {sheet.rows[0]?.[header] || "Empty"}</small></span>
              <select value={mapping[header] ?? "ignore"} onChange={event => { setMapping(current => ({ ...current, [header]: event.target.value as ImportField })); setPreview(null); setQuality(null); setImputePrice(false); setImputeQuantity(false); }}>
                {destinationFields.map(field => <option key={field.value} value={field.value}>{field.label}{field.required ? " (required)" : ""}</option>)}
                {attributeChoices.map(attribute => <option key={attribute.id} value={`attribute:${attribute.id}`}>Attribute: {attribute.label}</option>)}
              </select></label>)}</div><button className="button button--primary" type="button" disabled={busy} onClick={() => void validate()}>{busy ? "Checking…" : "Validate file"}</button></section></>}
        {quality && <fieldset className="transfer-imputation"><legend>Optional fill for missing numeric values</legend>
          <p>These are proposed median values for this import only. Nothing is filled unless you explicitly select a field and revalidate. The API recomputes the median and records the treatment.</p>
          {quality.analyticalImputation.filter(item => item.column === sheet?.headers.find(header => mapping[header] === "price")).map(item =>
            <label key={item.column}><input type="checkbox" checked={imputePrice} onChange={event => { setImputePrice(event.target.checked); setPreview(null); }}/>
              Fill missing prices with median {item.proposedValue} ({item.missingBefore} cells)</label>)}
          {quality.analyticalImputation.filter(item => item.column === sheet?.headers.find(header => mapping[header] === "quantity")).map(item =>
            <label key={item.column}><input type="checkbox" checked={imputeQuantity} onChange={event => { setImputeQuantity(event.target.checked); setPreview(null); }}/>
              Fill missing quantities with rounded median {Math.round(item.proposedValue)} ({item.missingBefore} cells)</label>)}
        </fieldset>}
        {preview && validation && <><div className="validation-summary">
          <Metric label="Rows" value={validation.total}/><Metric label="Ready" value={preview.ready}/>
          <Metric label="Invalid" value={preview.invalid}/><Metric label="Duplicates" value={preview.duplicates}/></div>
          {qualityError && <p className="transfer-error" role="status">{qualityError}</p>}
          {preview.imputation.length > 0 && <div className="transfer-guidance"><h3>Authorized fill in this preview</h3><ul>{preview.imputation.map(item =>
            <li key={item.field}>{item.field}: {item.filledCount} missing values will be filled with server-calculated {item.method} {item.value}.</li>)}</ul></div>}
          {quality && <section className="import-quality" aria-label="Dataset quality"><h3>Dataset quality</h3>
            <p className="import-quality-summary">{quality.rows} rows · {quality.columns} columns · {quality.duplicateCount} duplicate identifiers · {quality.validPercentage}% locally valid</p>
            <div className="import-quality-bars"><div><span>Valid</span><meter min={0} max={100} value={quality.validPercentage}/></div>
              <div><span>Invalid</span><meter min={0} max={100} value={quality.invalidPercentage}/></div></div>
            <div className="import-quality-section"><h4>Missing values by column</h4>
              <ul className="import-quality-stat-grid">{quality.missingByColumn.map(entry => <li key={entry.column}>
                <span className="import-quality-stat-name">{entry.column}</span>
                <strong>{entry.count} <small>missing</small></strong><span>{entry.percentage}% of rows</span>
              </li>)}</ul></div>
            <div className="import-quality-section"><h4>Data-type errors</h4>
              <ul className="import-quality-stat-grid">{quality.typeErrors.map(entry => <li key={entry.column}>
                <span className="import-quality-stat-name">{entry.column}</span>
                <strong>{entry.count} <small>non-numeric</small></strong>
              </li>)}</ul></div>
            <div className="import-quality-section"><h4>Analytical imputation preview</h4>
              <ul className="import-quality-imputation">{quality.analyticalImputation.map(entry => <li key={entry.column}>
                <strong>{entry.column}</strong><span>{entry.missingBefore} missing or invalid · proposed median {entry.proposedValue} from {entry.observedCount} observed values</span>
              </li>)}</ul><p className="import-quality-note">Preview only. Saved drafts are unchanged unless you explicitly select a fill option and confirm the import.</p></div>
            <div className="import-quality-section"><div className="import-quality-heatmap-heading"><div><h4>Missing-value pattern</h4>
              <p>Rows are products; columns are CSV fields. Each cell represents one value.</p></div>
              <div className="import-quality-legend" aria-label="Heatmap legend"><span><i className="is-present"/>Present (0 missing)</span><span><i className="is-missing"/>Missing (1 missing)</span></div></div>
              <div className="import-quality-heatmap" role="region" aria-label="Missing-value matrix; scroll horizontally to view all fields" tabIndex={0}>
                <table><caption className="sr-only">Missing values for the first {Math.min(quality.missingMatrix.length, 50)} rows. Present equals zero missing; missing equals one missing.</caption>
                  <thead><tr><th scope="col">Row</th>{quality.columnNames.map((name, index) => <th scope="col" key={`${name}-${index}`} title={name}>{name}</th>)}</tr></thead>
                  <tbody>{quality.missingMatrix.slice(0, 50).map((row, index) => <tr key={index}><th scope="row">{index + 1}</th>
                    {row.map((missing, column) => <td key={column} className={missing ? "is-missing" : "is-present"}
                      title={`Row ${index + 1}, ${quality.columnNames[column]}: ${missing ? "missing" : "present"}`}>
                      <span className="sr-only">{quality.columnNames[column]}: </span>{missing ? "1" : "0"}</td>)}</tr>)}</tbody></table></div>
              {quality.missingMatrix.length > 50 && <p className="import-quality-note">Showing the first 50 of {quality.missingMatrix.length} rows.</p>}
            </div><p className="import-quality-note">Analytical quality findings do not fill operational product fields.</p></section>}
          <div className="validation-list"><h3>Server row validation</h3>{preview.rows.map(row =>
            <article key={row.rowNumber}><div><strong>Row {row.rowNumber}: {validation.rows.find(item => item.rowNumber === row.rowNumber)?.listing.title || "Untitled product"}</strong><span>{row.status}</span></div>
              <p>{(() => { const listing = validation.rows.find(item => item.rowNumber === row.rowNumber)?.listing;
                return `Category: ${listing?.subcategory || listing?.category || "missing"} · Price: ${listing?.price || "missing"} · Quantity: ${listing?.quantity || "missing"}`; })()}</p>
              {row.issues.length ? <ul>{row.issues.map((issue, index) => <li key={index}>{issue}</li>)}</ul> : <p>Ready to import as a private draft.</p>}</article>)}</div>
          <button className="button button--primary" type="button" disabled={!preview.ready || busy} onClick={() => dialogRef.current?.showModal()}>Preview & confirm {preview.ready} drafts</button></>}
        {result && <div className="import-result" role="status"><h3>Import {result.status}</h3>
          <p>{result.created} drafts created · {result.skipped} skipped.</p><Link href="/dashboard/new-products/products">View imported products</Link></div>}
      </section>
      <section className="transfer-panel" aria-labelledby="export-title"><p className="section-kicker">Export products</p>
        <h2 id="export-title">Download your store data</h2><p>The API selects only products owned by this store. No identity or authentication fields are exported.</p>
        <div className="export-controls"><label><span>Search title or SKU</span><input value={exportSearch} maxLength={120} onChange={event => setExportSearch(event.target.value)} placeholder="All products"/></label>
          <label><span>Status</span><select value={exportStatus} onChange={event => setExportStatus(event.target.value)}>
            <option value="all">All statuses</option><option value="published">Published</option><option value="draft">Draft</option>
            <option value="deactivated">Deactivated</option><option value="archived">Archived</option><option value="sold_out">Sold out</option>
          </select></label></div>
        <fieldset><legend>File format</legend><label><input type="radio" checked={format === "csv"} onChange={() => setFormat("csv")}/> CSV</label>{" "}
          <label><input type="radio" checked={format === "xlsx"} onChange={() => setFormat("xlsx")}/> XLSX</label></fieldset>
        <p className="export-fields">Included fields: ID, SKU, product name, description, category, subcategory, price, quantity, status and last updated.</p>
        <button className="button button--primary" type="button" disabled={busy} onClick={() => void exportProducts()}>Download {format.toUpperCase()}</button>
        <p>Up to 10,000 records per download. XLSX is converted locally from the authenticated server export.</p>
      </section>
    </div>
    <dialog ref={dialogRef} className="confirmation-dialog"><p className="section-kicker">Final import confirmation</p>
      <h2>Create {preview?.ready ?? 0} draft listings?</h2><p>Only server-validated rows will be saved. Invalid and duplicate rows are excluded. Drafts remain private.</p>
      <div><button className="button button--secondary" type="button" onClick={() => dialogRef.current?.close()}>Return to preview</button>
        <button className="button button--primary" type="button" disabled={busy || !preview?.ready} onClick={() => void confirmImport()}>{busy ? "Importing…" : "Confirm Import"}</button></div>
    </dialog>
  </main></PublicShell>;
}

function Metric({ label, value }: { label: string; value: number }) {
  return <article><span>{label}</span><strong>{value}</strong></article>;
}
