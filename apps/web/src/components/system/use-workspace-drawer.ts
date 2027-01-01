"use client";

import { useEffect, useRef, useState, type KeyboardEvent } from "react";

// Shared behavior for the existing seller and FORGE drawers; desktop stays persistent.
export function useWorkspaceDrawer(manageSiblingInert = false) {
  const [open, setOpen] = useState(false), [mobile, setMobile] = useState(false);
  const toggle = useRef<HTMLButtonElement>(null), sidebar = useRef<HTMLElement>(null);
  useEffect(() => {
    const query = window.matchMedia("(max-width:1100px)");
    const sync = () => { setMobile(query.matches); if (!query.matches) setOpen(false); };
    sync(); query.addEventListener("change", sync);
    return () => query.removeEventListener("change", sync);
  }, []);
  useEffect(() => {
    if (!open || !mobile) return;
    const before = document.body.style.overflow, button = toggle.current;
    const content = manageSiblingInert ? sidebar.current?.closest(".seller-workspace")?.querySelector<HTMLElement>(".seller-workspace__content") : null;
    if (content) content.inert = true;
    document.body.style.overflow = "hidden";
    sidebar.current?.querySelector<HTMLElement>("a[href],button")?.focus();
    return () => { document.body.style.overflow = before; if (content) content.inert = false; button?.focus(); };
  }, [open, mobile, manageSiblingInert]);
  const onKeyDown = (event: KeyboardEvent<HTMLElement>) => {
    if (!open || !mobile) return;
    if (event.key === "Escape") { event.preventDefault(); setOpen(false); }
    if (event.key !== "Tab") return;
    const links = Array.from(sidebar.current?.querySelectorAll<HTMLElement>("a[href],button:not(:disabled)") ?? []);
    const first = links[0], last = links.at(-1);
    if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last?.focus(); }
    if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first?.focus(); }
  };
  return { open, setOpen, mobile, toggle, sidebar, onKeyDown };
}
