"use client";

import Link from "next/link";
import { useCallback, useEffect, useRef, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import {
  executeBulkRollback, getBulkHistoryDetail, listBulkHistory, previewBulkRollback,
  type BulkHistoryDetail, type BulkHistoryItem, type BulkRollbackPreview,
} from "@/services/product-api";

const operationLabels: Record<string, string> = {
  set_price: "Price update", set_quantity: "Quantity update", deactivate: "Deactivation",
  archive: "Archive", import: "Import", export: "Export", rollback: "Rollback",
};

export function OperationHistoryPage() {
  const [history, setHistory] = useState<BulkHistoryItem[] | null>(null);
  const [selected, setSelected] = useState<BulkHistoryItem | null>(null);
  const [detail, setDetail] = useState<BulkHistoryDetail | null>(null);
  const [preview, setPreview] = useState<BulkRollbackPreview | null>(null);
  const [rollbackId, setRollbackId] = useState<string | null>(null);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const detailDialog = useRef<HTMLDialogElement>(null);
  const rollbackDialog = useRef<HTMLDialogElement>(null);

  const refresh = useCallback(async () => {
    try { setHistory(await listBulkHistory()); setError(""); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Operation history could not be loaded."); setHistory([]); }
  }, []);
  useEffect(() => { queueMicrotask(() => { void refresh(); }); }, [refresh]);

  async function openDetail(record: BulkHistoryItem) {
    setBusy(true); setError("");
    try { setDetail(await getBulkHistoryDetail(record.operationId)); setSelected(record); detailDialog.current?.showModal(); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Operation details could not be loaded."); }
    finally { setBusy(false); }
  }

  async function openRollback(record: BulkHistoryItem) {
    setBusy(true); setError("");
    try {
      const assessment = await previewBulkRollback(record.operationId);
      setPreview(assessment); setSelected(record); setRollbackId(crypto.randomUUID());
      rollbackDialog.current?.showModal();
    } catch (cause) { setError(cause instanceof Error ? cause.message : "Rollback preview could not be loaded."); }
    finally { setBusy(false); }
  }

  async function confirmRollback() {
    if (!selected || !rollbackId || !preview?.eligible || busy) return;
    setBusy(true); setError("");
    try {
      // Recheck the authoritative snapshot immediately before executing.
      const fresh = await previewBulkRollback(selected.operationId);
      setPreview(fresh);
      if (fresh.consumed || !fresh.eligible || JSON.stringify(fresh.items) !== JSON.stringify(preview.items)) {
        setError("Product values changed. Review the refreshed rollback preview before confirming again.");
        return;
      }
      const result = await executeBulkRollback(selected.operationId, rollbackId);
      setMessage(`${result.restored} product values restored; ${result.skipped} skipped. Rollback ID: ${result.operationId}`);
      rollbackDialog.current?.close(); setPreview(null); setRollbackId(null);
      await refresh();
    } catch (cause) { setError(cause instanceof Error ? cause.message : "Rollback could not be completed."); }
    finally { setBusy(false); }
  }

  return <PublicShell><div className="history-page page-container">
    <header className="history-header"><div><Link className="management-back" href="/dashboard/new-products/bulk-preview">← Bulk Operations</Link><p className="section-kicker">TROVE seller center</p><h1>Operation History</h1><p>Server-recorded changes and guarded rollback for your store.</p></div><button className="button button--secondary" type="button" onClick={() => void refresh()}>Refresh history</button></header>
    {message && <p className="management-result" role="status">{message}</p>}
    {error && <p className="preview-blocker" role="alert">{error}</p>}
    {history === null ? <p className="management-loading" role="status">Loading operation history…</p> : <>
      <section className="history-summary" aria-label="History summary"><Summary label="Operations" value={history.length}/><Summary label="Completed" value={history.filter(item => item.status === "completed").length}/><Summary label="Rolled back" value={history.filter(item => item.rolledBack).length}/></section>
      {history.length === 0 ? <div className="management-empty"><h2>No recorded operations yet.</h2><p>Execute a bulk action to see its audit record here.</p><Link className="button button--primary" href="/dashboard/new-products/bulk-preview">Start Bulk Operation</Link></div> : <div className="history-table-wrap"><table className="history-table"><thead><tr><th>Date</th><th>Operation</th><th>Changed</th><th>Status</th><th>Rollback</th><th>Actions</th></tr></thead><tbody>{history.map(record => <tr key={record.operationId}><td>{new Date(record.executedAt ?? record.createdAt).toLocaleString("en-PK")}</td><td><strong>{operationLabels[record.operationType] ?? record.operationType}</strong><small>{record.operationId}</small></td><td>{record.changed}</td><td>{record.status}</td><td>{record.rolledBack ? "Completed" : ["set_price","set_quantity","deactivate","archive"].includes(record.operationType) ? "Available if unchanged" : "Not applicable"}</td><td><div className="history-actions"><button type="button" disabled={busy} onClick={() => void openDetail(record)}>View Details</button>{!record.rolledBack && record.status === "completed" && ["set_price","set_quantity","deactivate","archive"].includes(record.operationType) && <button type="button" disabled={busy} onClick={() => void openRollback(record)}>Review Rollback</button>}</div></td></tr>)}</tbody></table></div>}
    </>}
    <dialog ref={detailDialog} className="history-dialog" onClose={() => { setDetail(null); setSelected(null); }}><div className="bulk-dialog__heading"><h2>Operation details</h2><button type="button" aria-label="Close details" onClick={() => detailDialog.current?.close()}>×</button></div>{selected && <p>{operationLabels[selected.operationType] ?? selected.operationType} · {selected.operationId}</p>}{detail?.items.length ? <div className="history-change-list">{detail.items.map(item => <article key={item.productId}><div><strong>{item.title}</strong><span>{item.productId}</span></div><p>{JSON.stringify(item.before)} → {JSON.stringify(item.after)}</p><span>{item.outcome}</span></article>)}</div> : <p>No per-product changes were recorded.</p>}</dialog>
    <dialog ref={rollbackDialog} className="history-dialog history-dialog--rollback" onClose={() => { setPreview(null); setSelected(null); }}><div className="bulk-dialog__heading"><h2>Review rollback</h2><button type="button" aria-label="Close rollback preview" onClick={() => rollbackDialog.current?.close()}>×</button></div>{preview && <><p>Restore only values that still match the completed operation. Changes made afterward are excluded.</p><div className="rollback-counts"><Summary label="Eligible" value={preview.eligible}/><Summary label="Excluded" value={preview.excluded}/></div><div className="rollback-list">{preview.items.map(item => <article key={item.productId}><strong>{item.title}</strong><span>{String(item.current)} → {String(item.before)}</span><small>{item.eligible ? "Eligible" : item.reason}</small></article>)}</div><div className="dialog-actions"><button className="button button--secondary" type="button" onClick={() => rollbackDialog.current?.close()}>Cancel</button><button className="button button--primary" type="button" disabled={busy || !preview.eligible || preview.consumed} onClick={() => void confirmRollback()}>{busy ? "Checking…" : "Confirm Rollback"}</button></div></>}</dialog>
  </div></PublicShell>;
}

function Summary({ label, value }: { label: string; value: number }) { return <article><span>{label}</span><strong>{value}</strong></article>; }
