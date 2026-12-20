"use client";
import {ThemeSelect} from "@/components/system/theme-select";

import Link from "next/link";
import { useEffect, useRef, useState } from "react";
import { createOwnSection, getOwnSections } from "@/lib/seller-api";
import { shopSectionLimit, shopSectionNameLimit } from "@/services/shop-sections";
import type { ShopSection } from "@/types/shop-section";

export function ShopSectionSelector({ storeId, value, onChange }: { storeId: string; value?: string; onChange: (sectionId?: string) => void }) {
  const [sections, setSections] = useState<ShopSection[]>([]);
  const [loaded, setLoaded] = useState(false);
  const [busy, setBusy] = useState(false);
  const [open, setOpen] = useState(false);
  const [name, setName] = useState("");
  const [error, setError] = useState("");
  const dialog = useRef<HTMLDialogElement>(null);

  useEffect(() => {
    if (!storeId) return;
    let cancelled = false;
    void getOwnSections().then((items) => {
      if (cancelled) return;
      setSections(items);
      setLoaded(true);
    }).catch((cause) => {
      if (cancelled) return;
      setError(cause instanceof Error ? cause.message : "Shop sections could not be loaded.");
    });
    return () => { cancelled = true; };
  }, [storeId]);

  useEffect(() => {
    if (loaded && value && !sections.some((section) => section.id === value)) onChange(undefined);
  }, [loaded, onChange, sections, value]);

  function requestCreate() {
    if (sections.length >= shopSectionLimit) {
      setError("You've reached the maximum of 30 shop sections. Remove an existing section before creating another.");
      return;
    }
    setName("");
    setError("");
    setOpen(true);
    window.setTimeout(() => dialog.current?.showModal(), 0);
  }

  function close() {
    dialog.current?.close();
    setOpen(false);
  }

  async function create() {
    setBusy(true);
    try {
      const section = await createOwnSection(name);
      setSections((current) => [...current, section]);
      onChange(section.id);
      close();
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "The section could not be created.");
    } finally {
      setBusy(false);
    }
  }

  return <div className="shop-section-selector">
    <label className="listing-field" htmlFor="sectionId">
      Shop Section (Optional)
      <ThemeSelect id="sectionId" value={value && sections.some((section) => section.id === value) ? value : ""} disabled={!loaded} onChange={(event) => event.target.value === "__create" ? requestCreate() : onChange(event.target.value || undefined)}>
        <option value="">No Section</option>
        {sections.map((section) => <option value={section.id} key={section.id}>{section.name}</option>)}
        {sections.length < shopSectionLimit && <option value="__create">+ Create New Section</option>}
      </ThemeSelect>
      <small>{loaded ? "Sections organize this product inside your storefront and do not change its marketplace category." : error ? "Sections are unavailable; try reloading this page." : "Loading shop sections…"}</small>
    </label>
    {error && !open && <div className="section-inline-note" role="status"><span>{error}</span><Link href="/dashboard/new-products/sections">Manage sections</Link></div>}
    <dialog ref={dialog} className="section-form-dialog" onCancel={close}>
      {open && <><p className="section-kicker">Store organization</p><h2>Create shop section</h2><p>Create a flat storefront section without leaving this listing.</p><label><span>Section name</span><input autoFocus value={name} maxLength={shopSectionNameLimit} onChange={(event) => { setName(event.target.value); setError(""); }} /></label>{error && <p className="field-error" role="alert">{error}</p>}<div className="dialog-actions"><button type="button" className="button button--secondary" disabled={busy} onClick={close}>Cancel</button><button type="button" className="button button--primary" disabled={busy} onClick={() => void create()}>{busy ? "Creating…" : "Create and select"}</button></div></>}
    </dialog>
  </div>;
}
