"use client";

import Image from "next/image";
import {getUserProfile} from "@/services/account-profile";
import Link from "next/link";
import {getAcquisitionTransition} from "@/services/item-lifecycle";
import { useSearchParams,useRouter } from "next/navigation";
import { useEffect, useRef, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { localities } from "@/data/marketplace";
import { readAuthSession, type AuthSession } from "@/lib/auth";
import { getOwnReuseStore } from "@/lib/seller-api";
import { getCategoryConfiguration, getEffectiveReuseAttributes } from "@/services/category-configuration";
import { categoryOptions, getOwnedReuseListing, getPersonalReuseCategories, getPersonalReuseLocationSuggestion, personalDefinitions, persistReuseListing, type PersonalCategory, type ReusePathway } from "@/services/reuse-listing-api";
import type { CategoryAttribute } from "@/types/category-configuration";
import {
  reuseConditions,
  type ReuseListing,
  type ReuseRepairDisclosure,
} from "@/types/reuse";

type FormState = {
  title: string;
  description: string;
  category: string;
  brand: string;
  model: string;
  condition: ReuseListing["condition"];
  classification: ReuseListing["classification"];
  price: string;
  negotiable: boolean;
  quantity: string;
  locality: ReuseListing["locality"];
  communityRegion: string;
  communityCity: string;
  communityArea: string;
  contact: { phone: string; whatsapp: string; email: string; consent: boolean };
  usageDuration: string;
  purchaseDate: string;
  reasonForSelling: string;
  warrantyStatus: string;
  accessories: string;
  defects: string;
  sellerNotes: string;
  handoverMethods: string[];
  paymentMethods: NonNullable<ReuseListing["paymentMethods"]>;
  attributes: Record<string, string>;
  repairs: ReuseRepairDisclosure[];
  media: ReuseListing["media"];
};
const blank: FormState = {
  title: "",
  description: "",
  category: "",
  brand: "",
  model: "",
  condition: "Good",
  classification: "Pre-owned",
  price: "",
  negotiable: false,
  quantity: "1",
  locality: "DHA Phase 6",
  communityRegion: "",
  communityCity: "",
  communityArea: "",
  contact: { phone: "", whatsapp: "", email: "", consent: false },
  usageDuration: "",
  purchaseDate: "",
  reasonForSelling: "",
  warrantyStatus: "",
  accessories: "",
  defects: "",
  sellerNotes: "",
  handoverMethods: [],
  paymentMethods: [],
  attributes: {},
  repairs: [],
  media: [],
};
const split = (value: string) =>
  value
    .split("\n")
    .map((item) => item.trim())
    .filter(Boolean);
const toForm = (item: ReuseListing): FormState => ({
  title: item.title,
  description: item.description,
  category: item.category,
  brand: item.brand ?? "",
  model: item.model ?? "",
  condition: item.condition,
  classification: item.classification,
  price: String(item.askingPrice),
  negotiable: item.negotiable,
  quantity: String(item.quantity ?? 1),
  locality: item.locality,
  communityRegion: item.communityRegion ?? "",
  communityCity: item.communityCity ?? "",
  communityArea: item.communityArea ?? "",
  contact: { phone: item.contact?.phone ?? "", whatsapp: item.contact?.whatsapp ?? "", email: item.contact?.email ?? "", consent: item.contact?.consent ?? false },
  usageDuration: item.usageDuration ?? "",
  purchaseDate: item.purchaseDate ?? "",
  reasonForSelling: item.reasonForSelling ?? "",
  warrantyStatus: item.warrantyStatus ?? "",
  accessories: (item.accessories ?? []).join("\n"),
  defects: (item.defects ?? []).join("\n"),
  sellerNotes: item.sellerNotes ?? "",
  handoverMethods: item.handoverMethods,
  paymentMethods: item.paymentMethods ?? [],
  attributes: Object.fromEntries(
    item.attributes.map((value) => [value.label, value.value]),
  ),
  repairs: item.repairHistory,
  media: item.media,
});

export function ReuseListingForm({
  mode,
  itemId,
  pathway = "professional",
}: {
  mode: "create" | "edit";
  itemId?: string;
  pathway?: ReusePathway;
}) {
  const transitionId=useSearchParams().get("transition")??undefined;
  const router = useRouter(),
    fileRef = useRef<HTMLInputElement>(null),
    pendingId = useRef<string | null>(null),
    [session, setSession] = useState<AuthSession | null>(null),
    [data, setData] = useState<FormState>(blank),
    [original, setOriginal] = useState<ReuseListing | null>(null),
    [categories, setCategories] = useState<string[]>([]),
    [categoryIds, setCategoryIds] = useState<Record<string, string>>({}),
    [personalCategories, setPersonalCategories] = useState<PersonalCategory[]>([]),
    [definitions, setDefinitions] = useState<CategoryAttribute[]>([]),
    [pendingDefinitions, setPendingDefinitions] = useState<CategoryAttribute[]>([]),
    [storeName, setStoreName] = useState("Seller"),
    [ready, setReady] = useState(false),
    [blocked, setBlocked] = useState(""),
    [errors, setErrors] = useState<Record<string, string>>({}),
    [notice, setNotice] = useState(""),
    [preview, setPreview] = useState(false),
    [saving, setSaving] = useState(false),
    [draggedMediaId, setDraggedMediaId] = useState<string | null>(null),
    [dragTargetMediaId, setDragTargetMediaId] = useState<string | null>(null),
    [categoryPending, setCategoryPending] = useState<string | null>(null);
  useEffect(()=>{if(!ready||mode!=="create"||!transitionId||original)return;let active=true;void getAcquisitionTransition(transitionId).then(t=>{if(active){if(t.state!=="pending"||t.targetMode!=="reuse"||pathway!=="personal")throw new Error("This transition is not available for community resale.");setData(d=>({...d,title:t.source.title,quantity:String(t.quantity)}));}}).catch(e=>{if(active)setBlocked(e.message)});return()=>{active=false;};},[ready,mode,transitionId,original,pathway]);
  useEffect(() => {
    let active = true;
    void readAuthSession().then(async (current) => {
      if (!active) return;
      if (!current) {
        router.replace(
          `/auth/login?next=${encodeURIComponent(pathway === "personal" ? mode === "create" ? "/account/reuse/listings/new" : `/account/reuse/listings/${itemId}/edit` : mode === "create" ? "/reuse/sell/new" : `/reuse/sell/${itemId}/edit`)}`,
        );
        return;
      }
      let configuredCategories: string[];
      let resolvedStoreName = "Seller";
      let completed = false;
      try {
        if (pathway === "personal") {
          const options = await getPersonalReuseCategories();
          setPersonalCategories(options);
          configuredCategories = options.map((category) => category.name);
          setCategoryIds(Object.fromEntries(options.map((category) => [category.name, category.id])));
          resolvedStoreName = current.fullName || "Individual Seller";
          setStoreName(resolvedStoreName);
          completed = true;
        } else {
          const [config, store] = await Promise.all([getCategoryConfiguration("reuse"), getOwnReuseStore()]);
          const options = categoryOptions(config);
          configuredCategories = options.map((category) => category.name);
          setCategoryIds(Object.fromEntries(options.map((category) => [category.name, category.id])));
          setStoreName(store.name);
          resolvedStoreName = store.name;
          completed = Boolean(config.configuration.completedAt);
        }
      } catch {
        if (active) { setBlocked("RELAY category configuration could not be loaded. Try again when the service is available."); setReady(true); }
        return;
      }
      if (!active) return;
      setSession(current);
      setCategories(configuredCategories);
      if (!completed || !configuredCategories.length) {
        setBlocked(
          "Complete Reuse category configuration before creating or editing listings.",
        );
        setReady(true);
        return;
      }
      if (mode === "create") {
        if (pathway === "personal") {
          const suggestion = await getPersonalReuseLocationSuggestion().catch(() => null);
          if (!active) return;
          setData({ ...blank, locality: "" as ReuseListing["locality"], communityCity: suggestion?.city ?? "", communityArea: suggestion?.area ?? "" });
        }
        const key = `conflumix:reuse:pending:${current.email.toLowerCase()}`;
        const pending = sessionStorage.getItem(key);
        if (pending && /^[0-9a-f-]{36}$/i.test(pending)) {
          try {
            const saved = await getOwnedReuseListing(pending, current.email, resolvedStoreName, pathway);
            if (saved.lifecycle === "draft") { pendingId.current = saved.id; setOriginal(saved); setData(toForm(saved)); router.replace(pathway === "personal" ? `/account/reuse/listings/${saved.id}/edit` : `/reuse/sell/${saved.id}/edit`); return; }
          } catch { sessionStorage.removeItem(key); }
        }
      }
      if (mode === "edit") {
        if (!itemId || !/^[a-z0-9-]+$/i.test(itemId)) {
          setBlocked("This listing identifier is invalid.");
          setReady(true);
          return;
        }
        let item: ReuseListing;
        try { item = await getOwnedReuseListing(itemId, current.email, resolvedStoreName, pathway); }
        catch (cause) { setBlocked(cause instanceof Error ? cause.message : "The requested RELAY listing was not found."); setReady(true); return; }
        if (item.lifecycle !== "draft" && item.status !== "Active") {
          setBlocked(
            `This ${item.status.toLowerCase()} listing is read-only because no supported edit transition exists for its current state.`,
          );
          setReady(true);
          return;
        }
        if (item.category && !configuredCategories.includes(item.category)) {
          setBlocked(
            "This listing’s category is no longer configured. Re-enable it before editing.",
          );
          setReady(true);
          return;
        }
        setOriginal(item);
        setData(toForm(item));
      }
      setReady(true);
    });
    return () => {
      active = false;
    };
  }, [itemId, mode, pathway, router]);
  useEffect(() => {
    let active = true;
    const id = categoryIds[data.category];
    if (!id) { queueMicrotask(() => { if (active) setDefinitions([]); }); return () => { active = false; }; }
    if (pathway === "personal") { queueMicrotask(() => { if (active) setDefinitions(personalDefinitions(personalCategories, id)); }); }
    else void getEffectiveReuseAttributes(id).then((fields) => { if (active) setDefinitions(fields); }).catch(() => { if (active) setErrors((current) => ({ ...current, category: "Category fields could not be loaded." })); });
    return () => { active = false; };
  }, [categoryIds, data.category, pathway, personalCategories]);
  const dirty =
    ready &&
    !blocked &&
    JSON.stringify(data) !==
      JSON.stringify(original ? toForm(original) : pathway === "personal" ? { ...blank, locality: "" } : blank);
  useEffect(() => {
    const warn = (event: BeforeUnloadEvent) => {
      if (dirty) {
        event.preventDefault();
        event.returnValue = "";
      }
    };
    window.addEventListener("beforeunload", warn);
    return () => window.removeEventListener("beforeunload", warn);
  }, [dirty]);
  function update<K extends keyof FormState>(key: K, value: FormState[K]) {
    setData((current) => ({ ...current, [key]: value }));
    setErrors((current) => ({ ...current, [key]: "" }));
    setNotice("");
  }
  function reorderMedia(sourceId: string, targetId: string) {
    if (sourceId === targetId) return;
    const next = [...data.media];
    const from = next.findIndex((image) => image.id === sourceId);
    const to = next.findIndex((image) => image.id === targetId);
    if (from < 0 || to < 0) return;
    next.splice(to, 0, ...next.splice(from, 1));
    if (next[0]?.type === "video") return;
    update("media", next);
  }
  async function chooseCategory(value: string) {
    let next: CategoryAttribute[] = [];
    try { if (value) next = pathway === "personal" ? personalDefinitions(personalCategories, categoryIds[value]) : await getEffectiveReuseAttributes(categoryIds[value]); }
    catch { setErrors((current) => ({ ...current, category: "Category fields could not be loaded." })); return; }
    const incompatible = Object.keys(data.attributes).filter(
      (key) =>
        data.attributes[key] &&
        !next.some(
          (field) => field.label === key,
        ),
    );
    if (incompatible.length) {
      setPendingDefinitions(next);
      setCategoryPending(value);
      return;
    }
    setDefinitions(next);
    update("category", value);
  }
  function confirmCategory() {
    if (!categoryPending) return;
    const allowed = new Set(
      pendingDefinitions.map(
        (field) => field.label,
      ),
    );
    update(
      "attributes",
      Object.fromEntries(
        Object.entries(data.attributes).filter(([key]) => allowed.has(key)),
      ),
    );
    update("category", categoryPending);
    setDefinitions(pendingDefinitions);
    setCategoryPending(null);
  }
  async function chooseMedia(event: React.ChangeEvent<HTMLInputElement>) {
    const files = Array.from(event.target.files ?? []);
    if (data.media.length + files.length > 20) {
      setErrors((value) => ({
        ...value,
        media: "A listing can contain up to 20 photos.",
      }));
      return;
    }
    if (files.some((file) => !["image/jpeg", "image/png", "image/webp", ...(pathway === "personal" ? ["video/mp4"] : [])].includes(file.type) || file.size > 5 * 1024 * 1024) ||
        data.media.filter(media => media.type === "video").length + files.filter(file => file.type === "video/mp4").length > 2) {
      setErrors((value) => ({
        ...value,
        media: pathway === "personal" ? "Use JPEG, PNG or WebP photos and up to two MP4 clips, each no larger than 5 MB." : "Use JPEG, PNG, or WebP photos no larger than 5 MB each.",
      }));
      return;
    }
    const additions = await Promise.all(
      files.map(
        (file) =>
          new Promise<ReuseListing["media"][number]>((resolve, reject) => {
            const reader = new FileReader();
            reader.onload = () =>
              resolve({
                id: crypto.randomUUID(),
                src: String(reader.result),
                alt: `Local preview for ${file.name}`,
                type: file.type === "video/mp4" ? "video" : "image",
                local: true,
              });
            reader.onerror = () => reject(reader.error);
            reader.readAsDataURL(file);
          }),
      ),
    );
    const all = [...data.media, ...additions];
    update("media", [...all.filter(file => file.type === "image"), ...all.filter(file => file.type === "video")]);
    event.target.value = "";
  }
  function validate(publish: boolean) {
    const next: Record<string, string> = {};
    if (publish && !data.title.trim()) next.title = "Enter a product title.";
    if (publish && data.description.trim().length < 20)
      next.description = "Enter at least 20 characters describing the item.";
    if (publish && !data.category) next.category = "Choose a main category.";
    if (publish && !reuseConditions.includes(data.condition))
      next.condition = "Choose a valid condition.";
    if (
      publish &&
      (!Number.isFinite(Number(data.price)) || Number(data.price) <= 0)
    )
      next.price = "Enter a valid asking price greater than zero.";
    if (
      publish &&
      (!Number.isInteger(Number(data.quantity)) || Number(data.quantity) < 1)
    )
      next.quantity = "Enter a whole quantity of at least one.";
    if (publish && !data.media.some(media => media.type === "image"))
      next.media = "Add at least one photo before publishing.";
    if (data.media.length > 20)
      next.media = "A listing can contain up to 20 photos.";
    if (publish && pathway === "professional" && !data.handoverMethods.length)
      next.handoverMethods = "Choose at least one handover method.";
    if (publish && pathway === "professional" && !data.paymentMethods.length)
      next.paymentMethods = "Choose an available payment method.";
    if (publish && pathway === "professional" && !data.handoverMethods.includes("Seller-arranged local delivery"))
      next.handoverMethods = "Professional RELAY listings require seller delivery.";
    if (publish && pathway === "professional" &&
      !(data.paymentMethods.includes("Cash on Delivery") || data.paymentMethods.includes("Safepay")))
      next.paymentMethods = "Choose COD or Safepay for seller delivery.";
    if (publish && pathway === "personal") {
      if (!data.communityRegion || !data.communityCity.trim()) next.communityCity = "Choose a Pakistan region and enter your city.";
      if (!data.contact.consent || ![data.contact.phone, data.contact.whatsapp, data.contact.email].some(value => value.trim())) next.contact = "Choose at least one contact method and consent to sharing it.";
    }
    if (publish)
      definitions
        .filter((field) => field.isRequired)
        .forEach((field) => {
          if (!data.attributes[field.label]?.trim())
            next[`attribute-${field.id}`] = `${field.label} is required.`;
        });
    setErrors(next);
    if (Object.keys(next).length)
      document.getElementById(Object.keys(next)[0])?.focus();
    return !Object.keys(next).length;
  }
  function build(lifecycle: "draft" | "published"): ReuseListing {
    const now = new Date().toISOString(),
      price = Number(data.price) || 0;
    return {
      id: original?.id ?? pendingId.current ?? crypto.randomUUID(),
      title: data.title.trim() || "Untitled draft",
      description: data.description.trim(),
      category: data.category,
      locality: pathway === "personal" ? "" as ReuseListing["locality"] : data.locality,
      communityRegion: pathway === "personal" ? data.communityRegion : undefined,
      communityCity: pathway === "personal" ? data.communityCity.trim() : undefined,
      communityArea: pathway === "personal" ? data.communityArea.trim() : undefined,
      contact: pathway === "personal" ? data.contact : undefined,
      createdAt: original?.createdAt ?? now,
      askingPrice: price,
      previousAskingPrice:
        original && original.askingPrice !== price
          ? original.askingPrice
          : original?.previousAskingPrice,
      condition: data.condition,
      classification: data.classification,
      status: original?.status ?? "Active",
      availability: original?.availability ?? "Available",
      sellerType: pathway === "personal" ? "Individual" : original?.sellerType ?? "Local Business",
      sellerName:
        original?.sellerName ??
        (storeName || session?.fullName || "Seller"),
      sellerVerification: original?.sellerVerification ?? "Unverified",
      image: data.media[0]?.src,
      media: data.media,
      negotiable: data.negotiable,
      brand: data.brand || undefined,
      model: data.model || undefined,
      purchaseDate: data.purchaseDate || undefined,
      usageDuration: data.usageDuration || undefined,
      reasonForSelling: data.reasonForSelling || undefined,
      warrantyStatus: data.warrantyStatus || undefined,
      accessories: split(data.accessories),
      defects: split(data.defects),
      attributes: Object.entries(data.attributes)
        .filter(([, value]) => value.trim())
        .map(([label, value]) => ({ label, value })),
      sellerNotes: data.sellerNotes || undefined,
      handoverMethods: pathway === "personal" ? [] : data.handoverMethods,
      paymentMethods: pathway === "personal" ? [] : data.paymentMethods,
      repairHistory: data.repairs,
      priceHistory:
        original && original.askingPrice !== price
          ? [
              ...original.priceHistory,
              { id: crypto.randomUUID(), changedAt: now, askingPrice: price },
            ]
          : original?.priceHistory ??
            (price
              ? [{ id: crypto.randomUUID(), changedAt: now, askingPrice: price }]
              : []),
      ownerEmail: session?.email,
      quantity: pathway === "personal" ? 1 : Number(data.quantity) || 1,
      lifecycle,
      updatedAt: original?.updatedAt,
      version: original?.version,
      demo: false,
    };
  }
  async function save(lifecycle: "draft" | "published") {
    if (saving || (mode === "edit" && !dirty && lifecycle === "draft")) return;
    if (mode === "edit" && !dirty && lifecycle === "published" && original?.lifecycle === "published") {
      router.push(pathway === "personal" ? "/account/reuse/listings" : "/dashboard/reuse/listings");
      return;
    }
    if (!validate(lifecycle === "published")) return;
    setSaving(true);
    if (mode === "create" && !pendingId.current) { pendingId.current = crypto.randomUUID(); if (session) sessionStorage.setItem(`conflumix:reuse:pending:${session.email.toLowerCase()}`, pendingId.current); }
    try {
      const result = await persistReuseListing(build(lifecycle), (persisted) => { setOriginal(persisted); }, (imageId, path) => setData((current) => ({ ...current, media: current.media.map((image) => image.id === imageId ? { ...image, objectPath: path } : image) })), pathway, transitionId);
      setOriginal(result);
      setData(toForm(result));
      setNotice(
        lifecycle === "draft"
          ? original?.lifecycle === "published"
            ? "Changes saved to the published RELAY listing."
            : "Draft saved to your RELAY account. It is not publicly visible."
          : mode === "edit"
            ? "RELAY listing changes saved."
            : "RELAY listing published.",
      );
      if (lifecycle === "published") router.push(pathway === "personal" ? "/account/reuse/listings" : "/dashboard/reuse/listings");
      else if (mode === "create") router.replace(pathway === "personal" ? `/account/reuse/listings/${result.id}/edit` : `/reuse/sell/${result.id}/edit`);
      if (lifecycle === "published" && session) sessionStorage.removeItem(`conflumix:reuse:pending:${session.email.toLowerCase()}`);
    } catch (value) {
      setErrors({
        form:
          value instanceof Error
            ? value.message
            : "The listing could not be saved.",
      });
    } finally {
      setSaving(false);
    }
  }
  function cancel() {
    if (
      !dirty ||
      window.confirm("Discard your unsaved changes and leave this form?")
    )
      router.push(pathway === "personal" ? "/account/reuse/listings" : "/dashboard/reuse/listings");
  }
  if (!ready)
    return (
      <div className="route-loading" role="status">
        Loading Reuse listing form…
      </div>
    );
  if (blocked)
    return (
      <PublicShell>
        <main className="reuse-form-blocked page-container">
          <p className="section-kicker">Reuse Seller Center</p>
          <h1>
            {mode === "edit" ? "Listing cannot be edited" : "Setup required"}
          </h1>
          <p>{blocked}</p>
          <div>
            <Link
              className="button button--primary"
              href={pathway === "personal" ? "/account/reuse/listings" : "/dashboard/seller-center/reuse/categories"}
            >
              {pathway === "personal" ? "My listings" : "Configure Reuse categories"}
            </Link>
            <Link className="button button--secondary" href="/reuse">
              Return to Reuse
            </Link>
          </div>
        </main>
      </PublicShell>
    );
  return (
    <PublicShell>
      <main className="reuse-seller-page">
        <div className="page-container">
          <header className="reuse-listing-header">
            <div>
              <p className="section-kicker">
                {pathway === "personal" ? "Personal RELAY listing" : "RELAY Seller Center"}
              </p>
              <h1>
                {pathway === "personal"
                  ? mode === "create" ? "Post an Item" : "Edit Item"
                  : mode === "create" ? "Create Reuse Listing" : "Edit Reuse Listing"}
              </h1>
              <p>
                {pathway === "personal" ? "Share a personal item with local buyers. Save a draft or publish when ready." : "List a pre-owned, refurbished, or surplus item. Save a draft or publish when ready."}
              </p>
            </div>
            <button
              type="button"
              className="button button--secondary"
              onClick={() => setPreview(true)}
            >
              Preview
            </button>
          </header>
          {original && (
            <div className="prototype-banner">
              <strong>
                Current listing state: {original.lifecycle ?? "published"}
              </strong>
              <span>
                Status remains {original.status}; saving edits does not reset
                lifecycle status.
              </span>
            </div>
          )}
          {errors.form && (
            <p className="config-error" role="alert">
              {errors.form}
            </p>
          )}
          <div className="reuse-listing-layout">
            <form
              className="reuse-listing-form"
              onSubmit={(event) => {
                event.preventDefault();
                void save("published");
              }}
              noValidate
            >
              <Section title="Basic product information">
                <Field id="title" label="Product title" error={errors.title}>
                  <input
                    id="title"
                    value={data.title}
                    onChange={(e) => update("title", e.target.value)}
                    maxLength={120}
                  />
                </Field>
                <Field
                  id="category"
                  label="Main category"
                  error={errors.category}
                >
                  <select
                    id="category"
                    value={data.category}
                    onChange={(e) => void chooseCategory(e.target.value)}
                  >
                    <option value="">Choose a category</option>
                    {categories.map((value) => (
                      <option key={value}>{value}</option>
                    ))}
                  </select>
                </Field>
                <Field id="brand" label="Brand (optional)">
                  <input
                    id="brand"
                    value={data.brand}
                    onChange={(e) => update("brand", e.target.value)}
                  />
                </Field>
                <Field id="model" label="Model (optional)">
                  <input
                    id="model"
                    value={data.model}
                    onChange={(e) => update("model", e.target.value)}
                  />
                </Field>
                <Field
                  id="description"
                  label="Description"
                  error={errors.description}
                  wide
                >
                  <textarea
                    id="description"
                    rows={6}
                    value={data.description}
                    onChange={(e) => update("description", e.target.value)}
                  />
                </Field>
              </Section>
              <Section title="Category-specific attributes">
                {data.category ? (
                  definitions.map((field) => (
                    <Field
                      key={field.id}
                      id={`attribute-${field.id}`}
                      label={`${field.label}${field.isRequired ? " *" : ""}`}
                      error={errors[`attribute-${field.id}`]}
                    >
                      {field.dataType === "single_choice" || field.dataType === "boolean" ? (
                        <select id={`attribute-${field.id}`} value={data.attributes[field.label] ?? ""} onChange={(event) => update("attributes", { ...data.attributes, [field.label]: event.target.value })}>
                          <option value="">Choose a value</option>
                          {(field.dataType === "boolean" ? ["true", "false"] : field.allowedValues ?? []).map((value) => <option key={value} value={value}>{value === "true" ? "Yes" : value === "false" ? "No" : value}</option>)}
                        </select>
                      ) : (
                        <input id={`attribute-${field.id}`} type={field.dataType === "number" ? "number" : field.dataType === "date" ? "date" : "text"} step={field.dataType === "number" ? "any" : undefined} value={data.attributes[field.label] ?? ""} onChange={(event) => update("attributes", { ...data.attributes, [field.label]: event.target.value })}/>
                      )}
                    </Field>
                  ))
                ) : (
                  <p className="listing-empty">
                    {pathway === "personal" ? "Choose a RELAY category to load its item fields." : "Choose a configured main category to load its supported fields."}
                  </p>
                )}
              </Section>
              <Section title="Condition and item details">
                <Field
                  id="condition"
                  label="Product condition"
                  error={errors.condition}
                >
                  <select
                    id="condition"
                    value={data.condition}
                    onChange={(e) =>
                      update(
                        "condition",
                        e.target.value as FormState["condition"],
                      )
                    }
                  >
                    {reuseConditions.map((value) => (
                      <option key={value}>{value}</option>
                    ))}
                  </select>
                </Field>
                <Field id="classification" label="Classification">
                  <select
                    id="classification"
                    value={data.classification}
                    onChange={(e) =>
                      update(
                        "classification",
                        e.target.value as FormState["classification"],
                      )
                    }
                  >
                    <option>Pre-owned</option>
                    <option>Refurbished</option>
                    <option>Surplus</option>
                  </select>
                </Field>
                <Field id="usageDuration" label="Usage duration">
                  <input
                    id="usageDuration"
                    value={data.usageDuration}
                    onChange={(e) => update("usageDuration", e.target.value)}
                  />
                </Field>
                <Field id="purchaseDate" label="Purchase date (if known)">
                  <input
                    id="purchaseDate"
                    type="date"
                    value={data.purchaseDate}
                    onChange={(e) => update("purchaseDate", e.target.value)}
                  />
                </Field>
                <Field id="reasonForSelling" label="Reason for selling">
                  <input
                    id="reasonForSelling"
                    value={data.reasonForSelling}
                    onChange={(e) => update("reasonForSelling", e.target.value)}
                  />
                </Field>
                <Field id="warrantyStatus" label="Warranty status">
                  <input
                    id="warrantyStatus"
                    value={data.warrantyStatus}
                    onChange={(e) => update("warrantyStatus", e.target.value)}
                  />
                </Field>
                <Field
                  id="accessories"
                  label="Included accessories (one per line)"
                >
                  <textarea
                    id="accessories"
                    rows={4}
                    value={data.accessories}
                    onChange={(e) => update("accessories", e.target.value)}
                  />
                </Field>
                <Field
                  id="defects"
                  label="Known defects or damage (one per line)"
                >
                  <textarea
                    id="defects"
                    rows={4}
                    value={data.defects}
                    onChange={(e) => update("defects", e.target.value)}
                  />
                </Field>
                <Field id="sellerNotes" label="Seller notes" wide>
                  <textarea
                    id="sellerNotes"
                    rows={4}
                    value={data.sellerNotes}
                    onChange={(e) => update("sellerNotes", e.target.value)}
                  />
                </Field>
              </Section>
              <Section title="Price and availability">
                <Field
                  id="price"
                  label="Asking price (PKR)"
                  error={errors.price}
                >
                  <input
                    id="price"
                    inputMode="decimal"
                    value={data.price}
                    onChange={(e) => update("price", e.target.value)}
                  />
                </Field>
                {pathway === "professional" && <Field id="quantity" label="Quantity" error={errors.quantity}>
                  <input
                    id="quantity"
                    inputMode="numeric"
                    value={data.quantity}
                    onChange={(e) => update("quantity", e.target.value)}
                  />
                </Field>}
                <label className="reuse-check">
                  <input
                    type="checkbox"
                    checked={data.negotiable}
                    onChange={(e) => update("negotiable", e.target.checked)}
                  />
                  <span>Price is negotiable</span>
                </label>
                {(original ?
                  <Link className="button button--secondary" href={`/reuse/${original.id}/price-benchmark`}>
                    View market benchmark
                  </Link> : <p>Save this listing as a draft to compare its proposed asking price with genuine public RELAY observations.</p>)}
              </Section>
              <Section title={pathway === "personal" ? "Photos and short videos" : "Photos"}>
                <div className="reuse-media-manager">
                  <input
                    ref={fileRef}
                    className="sr-only"
                    type="file"
                    accept={pathway === "personal" ? "image/jpeg,image/png,image/webp,video/mp4" : "image/jpeg,image/png,image/webp"}
                    multiple
                    onChange={chooseMedia}
                  />
                  <button
                    type="button"
                    className="reuse-media-picker"
                    onClick={() => fileRef.current?.click()}
                  >
                    <strong>Select {pathway === "personal" ? "photos or videos" : "photos"}</strong>
                    <span>
                      {pathway === "personal" ? "Up to 20 media files, including two MP4 clips under 5 MB each." : "Up to 20 JPEG, PNG, or WebP images."} Local previews are
                      uploaded securely when saved. Drag to reorder; the first photo is the cover.
                    </span>
                  </button>
                  {errors.media && (
                    <p id="media" className="field-error" role="alert">
                      {errors.media}
                    </p>
                  )}
                  <div className="reuse-media-grid">
                    {data.media.map((media, index) => (
                      <figure
                        key={media.id}
                        tabIndex={0}
                        draggable
                        className={`${draggedMediaId === media.id ? "is-dragging" : ""} ${dragTargetMediaId === media.id ? "is-drag-target" : ""}`.trim()}
                        aria-label={`${media.alt}, position ${index + 1}${index === 0 ? ", cover photo" : ""}. Drag to reorder or use Alt and arrow keys.`}
                        onDragStart={(event) => {
                          setDraggedMediaId(media.id);
                          event.dataTransfer.effectAllowed = "move";
                          event.dataTransfer.setData("text/plain", media.id);
                        }}
                        onDragOver={(event) => {
                          event.preventDefault();
                          event.dataTransfer.dropEffect = "move";
                          setDragTargetMediaId(media.id);
                        }}
                        onDragLeave={() => setDragTargetMediaId((current) => current === media.id ? null : current)}
                        onDrop={(event) => {
                          event.preventDefault();
                          reorderMedia(event.dataTransfer.getData("text/plain") || draggedMediaId || "", media.id);
                          setDraggedMediaId(null);
                          setDragTargetMediaId(null);
                        }}
                        onDragEnd={() => { setDraggedMediaId(null); setDragTargetMediaId(null); }}
                        onKeyDown={(event) => {
                          if (!event.altKey || (event.key !== "ArrowLeft" && event.key !== "ArrowRight")) return;
                          event.preventDefault();
                          const target = data.media[index + (event.key === "ArrowLeft" ? -1 : 1)];
                          if (target) reorderMedia(media.id, target.id);
                        }}
                      >
                        <div className="reuse-media-photo">
                          {media.type === "video" ? <video src={media.src} controls preload="metadata" aria-label={media.alt} /> : <Image
                            src={media.src}
                            alt={media.alt}
                            fill
                            unoptimized
                            sizes="160px"
                          />}
                          {index === 0 && media.type === "image" && <span className="reuse-media-cover">Cover</span>}
                          <button
                            type="button"
                            className="reuse-media-remove"
                            aria-label={`Remove photo ${index + 1}`}
                            title="Remove photo"
                            onClick={() => {
                              if (!media.local && !window.confirm("Remove this saved photo when changes are saved?")) return;
                              update("media", data.media.filter((item) => item.id !== media.id));
                            }}
                          >
                            <svg aria-hidden="true" viewBox="0 0 24 24" width="18" height="18"><path d="M4 7h16M9 7V4h6v3m3 0-1 13H7L6 7m4 4v5m4-5v5" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" /></svg>
                          </button>
                        </div>
                      </figure>
                    ))}
                  </div>
                </div>
              </Section>
              <Section title="Repair and refurbishment disclosure">
                <RepairEditor
                  value={data.repairs}
                  onChange={(value) => update("repairs", value)}
                />
              </Section>
              {pathway === "personal" && <Section title="Your public location and contact choices">
                <p>Show only your city and general area. Do not enter a home address or precise coordinates.</p>
                <Field id="communityRegion" label="Province or region"><select id="communityRegion" value={data.communityRegion} onChange={event => update("communityRegion", event.target.value)}><option value="">Choose a region</option>{["Punjab","Sindh","Khyber Pakhtunkhwa","Balochistan","Islamabad Capital Territory","Gilgit-Baltistan","Azad Jammu and Kashmir"].map(value=><option key={value}>{value}</option>)}</select></Field>
                <Field id="communityCity" label="City" error={errors.communityCity}><input id="communityCity" value={data.communityCity} onChange={event => update("communityCity", event.target.value)} maxLength={80} /></Field>
                <Field id="communityArea" label="Area or locality (optional)"><input id="communityArea" value={data.communityArea} onChange={event => update("communityArea", event.target.value)} maxLength={100} /></Field>
                <p>Choose only the contact methods you want buyers to use. Your account email and private profile phone are never copied automatically.</p><button type="button" className="button button--secondary" onClick={()=>{void getUserProfile().then(profile=>setData(current=>({...current,contact:{...current.contact,phone:current.contact.phone||profile.phone,email:current.contact.email||profile.email}}))).catch(()=>setErrors(current=>({...current,contact:"Profile contact information is unavailable. Enter your preferred contact details."})))}}>Use my profile contact details</button>
                <Field id="contactPhone" label="Phone number (optional)"><input id="contactPhone" type="tel" inputMode="tel" value={data.contact.phone} onChange={event => update("contact", { ...data.contact, phone: event.target.value })} placeholder="03xx xxxxxxx" /></Field>
                <Field id="contactWhatsapp" label="WhatsApp number (optional)"><input id="contactWhatsapp" type="tel" inputMode="tel" value={data.contact.whatsapp} onChange={event => update("contact", { ...data.contact, whatsapp: event.target.value })} placeholder="03xx xxxxxxx" /></Field>
                <Field id="contactEmail" label="Email address (optional)"><input id="contactEmail" type="email" value={data.contact.email} onChange={event => update("contact", { ...data.contact, email: event.target.value })} placeholder="you@example.com" /></Field>
                <label className="reuse-check"><input type="checkbox" checked={data.contact.consent} onChange={event => update("contact", { ...data.contact, consent: event.target.checked })} /><span>I agree to display only the contact methods entered above on this community listing.</span></label>
                {errors.contact && <p id="contact" className="field-error" role="alert">{errors.contact}</p>}
                <p>CONFLUMIX connects you with interested people. You arrange any negotiation, payment, inspection and collection independently.</p>
              </Section>}
              {pathway === "professional" && <Section title="Location and delivery">
                <Field id="locality" label="Locality">
                  <select
                    id="locality"
                    value={data.locality}
                    onChange={(e) =>
                      update(
                        "locality",
                        e.target.value as FormState["locality"],
                      )
                    }
                  >
                    {localities.map((value) => (
                      <option key={value}>{value}</option>
                    ))}
                  </select>
                </Field>
                <fieldset className="reuse-handover">
                  <legend>Handover methods</legend>
                  {["Seller-arranged local delivery"].map((value) => (
                    <label key={value}>
                      <input
                        type="checkbox"
                        checked={data.handoverMethods.includes(value)}
                        onChange={(e) =>
                          update(
                            "handoverMethods",
                            e.target.checked
                              ? [...data.handoverMethods, value]
                              : data.handoverMethods.filter(
                                  (item) => item !== value,
                                ),
                          )
                        }
                      />
                      {value}
                    </label>
                  ))}
                  {errors.handoverMethods && (
                    <p id="handoverMethods" className="field-error">
                      {errors.handoverMethods}
                    </p>
                  )}
                </fieldset>
                <fieldset className="reuse-handover">
                  <legend>Accepted payment methods</legend>
                  {(["Cash on Delivery", "Safepay"] as const).map((value) => (
                    <label key={value}>
                      <input
                        type="checkbox"
                        checked={data.paymentMethods.includes(value)}
                        onChange={(event) => update("paymentMethods", event.target.checked
                          ? [...data.paymentMethods, value]
                          : data.paymentMethods.filter((method) => method !== value))}
                      />
                      {value}
                    </label>
                  ))}
                  {errors.paymentMethods && <p id="paymentMethods" className="field-error">{errors.paymentMethods}</p>}
                  <p>Set accurate Shipping &amp; Delivery terms in the RELAY Seller Center before publishing. COD and Safepay appear only when enabled and eligible.</p>
                </fieldset>
              </Section>}
              <div className="reuse-form-actions">
                <button
                  className="button button--secondary"
                  type="button"
                  disabled={saving || !dirty}
                  onClick={() => void save("draft")}
                >
                  {pathway === "personal" ? "Save Draft" : "Save & Draft"}
                </button>
                <button
                  className="button button--primary"
                  type="button"
                  disabled={saving}
                  onClick={() => void save("published")}
                >
                  {saving ? "Saving…" : pathway === "personal" ? original?.lifecycle === "published" ? "Update Item" : "Publish Item" : dirty ? "Save & Publish" : "Publish"}
                </button>
                <button
                  className="button button--secondary"
                  type="button"
                  onClick={cancel}
                >
                  Back
                </button>
              </div>
            </form>
            <aside className="reuse-form-aside">
              <strong>
                {dirty ? "Unsaved changes" : "No unsaved changes"}
              </strong>
              <p>{pathway === "personal" ? "Choose the item’s category directly. Your listing does not change a shop catalogue." : "Only configured categories appear. Listing values never modify category templates."}</p>
              <dl>
                <div>
                  <dt>Photos</dt>
                  <dd>{data.media.length}/20</dd>
                </div>
                <div>
                  <dt>Category</dt>
                  <dd>{data.category || "Not selected"}</dd>
                </div>
                <div>
                  <dt>Persistence</dt>
                  <dd>Saved to your RELAY account</dd>
                </div>
              </dl>
            </aside>
          </div>
          {notice && (
            <div className="product-toast" role="status">
              {notice}
            </div>
          )}
        </div>
      </main>
      {preview && <Preview data={data} onClose={() => setPreview(false)} />}{" "}
      {categoryPending && (
        <ConfirmCategory
          category={categoryPending}
          onCancel={() => setCategoryPending(null)}
          onConfirm={confirmCategory}
        />
      )}
    </PublicShell>
  );
}

function Section({
  title,
  children,
}: {
  title: string;
  children: React.ReactNode;
}) {
  return (
    <section className="reuse-form-section">
      <h2>{title}</h2>
      <div>{children}</div>
    </section>
  );
}
function Field({
  id,
  label,
  error,
  wide,
  children,
}: {
  id: string;
  label: string;
  error?: string;
  wide?: boolean;
  children: React.ReactNode;
}) {
  return (
    <label className={`reuse-form-field ${wide ? "is-wide" : ""}`} htmlFor={id}>
      {label}
      {children}
      {error && (
        <span className="field-error" role="alert">
          {error}
        </span>
      )}
    </label>
  );
}
function RepairEditor({
  value,
  onChange,
}: {
  value: ReuseRepairDisclosure[];
  onChange: (value: ReuseRepairDisclosure[]) => void;
}) {
  function add() {
    onChange([
      ...value,
      {
        id: crypto.randomUUID(),
        date: "",
        component: "",
        type: "DIY",
        notes: "",
      },
    ]);
  }
  return (
    <div className="reuse-repair-editor">
      {value.map((repair, index) => (
        <fieldset key={repair.id}>
          <legend>Disclosure {index + 1}</legend>
          <label>
            Date
            <input
              type="date"
              value={repair.date}
              onChange={(e) =>
                onChange(
                  value.map((item) =>
                    item.id === repair.id
                      ? { ...item, date: e.target.value }
                      : item,
                  ),
                )
              }
            />
          </label>
          <label>
            Component
            <input
              value={repair.component}
              onChange={(e) =>
                onChange(
                  value.map((item) =>
                    item.id === repair.id
                      ? { ...item, component: e.target.value }
                      : item,
                  ),
                )
              }
            />
          </label>
          <label>
            Type
            <select
              value={repair.type}
              onChange={(e) =>
                onChange(
                  value.map((item) =>
                    item.id === repair.id
                      ? {
                          ...item,
                          type: e.target.value as ReuseRepairDisclosure["type"],
                        }
                      : item,
                  ),
                )
              }
            >
              <option>DIY</option>
              <option>Third-party</option>
              <option>Authorized</option>
            </select>
          </label>
          <label>
            Notes
            <textarea
              rows={3}
              value={repair.notes}
              onChange={(e) =>
                onChange(
                  value.map((item) =>
                    item.id === repair.id
                      ? { ...item, notes: e.target.value }
                      : item,
                  ),
                )
              }
            />
          </label>
          <label>
            Parts warranty
            <input
              value={repair.partsWarranty ?? ""}
              onChange={(e) =>
                onChange(
                  value.map((item) =>
                    item.id === repair.id
                      ? { ...item, partsWarranty: e.target.value }
                      : item,
                  ),
                )
              }
            />
          </label>
          <button
            type="button"
            onClick={() =>
              onChange(value.filter((item) => item.id !== repair.id))
            }
          >
            Remove disclosure
          </button>
        </fieldset>
      ))}
      <button type="button" className="button button--secondary" onClick={add}>
        Add repair disclosure
      </button>
      <p>
        All repair details are seller-provided. “Authorized” does not mean
        CONFLUMIX verified the repair.
      </p>
    </div>
  );
}
function Preview({ data, onClose }: { data: FormState; onClose: () => void }) {
  const close = useRef<HTMLButtonElement>(null);
  useEffect(() => {
    close.current?.focus();
    const key = (event: KeyboardEvent) => event.key === "Escape" && onClose();
    window.addEventListener("keydown", key);
    return () => window.removeEventListener("keydown", key);
  }, [onClose]);
  return (
    <div
      className="listing-preview-backdrop"
      role="dialog"
      aria-modal="true"
      aria-labelledby="reuse-preview-title"
    >
      <section className="reuse-preview-dialog">
        <button
          ref={close}
          type="button"
          onClick={onClose}
          aria-label="Close preview"
        >
          ×
        </button>
        <p className="section-kicker">Unpublished preview</p>
        <h2 id="reuse-preview-title">
          {data.title || "Untitled Reuse listing"}
        </h2>
        {data.media[0] && (
          <div className="reuse-preview-image">
            <Image
              src={data.media[0].src}
              alt={data.media[0].alt}
              fill
              unoptimized
            />
          </div>
        )}
        <strong>PKR {Number(data.price || 0).toLocaleString()}</strong>
        <p>{data.description || "No description entered yet."}</p>
        <small>
          Opening this preview does not save or publish the listing.
        </small>
      </section>
    </div>
  );
}
function ConfirmCategory({
  category,
  onCancel,
  onConfirm,
}: {
  category: string;
  onCancel: () => void;
  onConfirm: () => void;
}) {
  return (
    <div
      className="listing-preview-backdrop"
      role="dialog"
      aria-modal="true"
      aria-labelledby="category-change-title"
    >
      <section className="reuse-preview-dialog">
        <h2 id="category-change-title">Change category to {category}?</h2>
        <p>
          Values that are not defined for the new category will be removed from
          this form. Common listing fields and compatible attribute labels are
          preserved.
        </p>
        <div>
          <button
            className="button button--secondary"
            type="button"
            onClick={onCancel}
          >
            Keep current category
          </button>
          <button
            className="button button--primary"
            type="button"
            onClick={onConfirm}
          >
            Change category
          </button>
        </div>
      </section>
    </div>
  );
}
