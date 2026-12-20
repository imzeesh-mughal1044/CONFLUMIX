"use client";
import {LocationSelector} from "@/components/system/location-selector";
import {ThemeSelect} from "@/components/system/theme-select";

import Image from "next/image";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { getUserProfile } from "@/services/account-profile";
import { ChangeEvent, useEffect, useMemo, useRef, useState } from "react";
import { readAuthProfile, readAuthSession, syncAuthProfile } from "@/lib/auth";
import { attachSellerDocuments, downloadSellerDocument, getSellerDraft, reopenSellerDraft, saveSellerDraft, submitSellerDraft, uploadSellerDocument } from "@/lib/seller-api";
import { emailPattern } from "@/lib/validation";
import { calculateSellerCompletion, cnicPattern, emptySellerSetup, phonePattern, sellerDeclaration } from "@/services/seller-setup";
import type { DeliveryOption, PaymentMethod, SellerSetup, SensitiveSellerDraft } from "@/types/seller-setup";

const steps = ["Personal information", "Store information", "Preferences", "Review"];
const imageTypes = ["image/jpeg", "image/png", "image/webp"];
const maxImageBytes = 5 * 1024 * 1024;

function formatCnic(value: string) {
  const digits = value.replace(/\D/g, "").slice(0, 13);
  if (digits.length <= 5) return digits;
  if (digits.length <= 12) return `${digits.slice(0, 5)}-${digits.slice(5)}`;
  return `${digits.slice(0, 5)}-${digits.slice(5, 12)}-${digits.slice(12)}`;
}

export function SellerSetupPage() {
  const router = useRouter();
  const summaryRef = useRef<HTMLDivElement>(null);
  const [marketplace, setMarketplace] = useState<"new-products" | "reuse">("new-products");
  const [setup, setSetup] = useState<SellerSetup>(emptySellerSetup);
  const [sensitive, setSensitive] = useState<SensitiveSellerDraft>({ cnicNumber: "", cnicFront: null, cnicBack: null });
  const [step, setStep] = useState(0);
  const [ready, setReady] = useState(false);
  const [completed, setCompleted] = useState(false);
  const [needsCorrection, setNeedsCorrection] = useState(false);
  const [documentsReceived, setDocumentsReceived] = useState(false);
  const [frontPath, setFrontPath] = useState<string | null>(null);
  const [backPath, setBackPath] = useState<string | null>(null);
  const [documentBusy, setDocumentBusy] = useState(false);
  const [draftVersion, setDraftVersion] = useState(0);
  const [saving, setSaving] = useState(false);
  const [notice, setNotice] = useState("");
  const [errors, setErrors] = useState<Record<string, string>>({});

  useEffect(() => {
    let active = true;
    void readAuthSession().then(async (session) => {
      if (!active) return;
      if (!session) { router.replace("/auth/login?next=%2Fdashboard%2Fseller-center%2Fsetup"); return; }
      try {
        const [draft, profile, personal] = await Promise.all([getSellerDraft(), readAuthProfile(), getUserProfile().catch(()=>null)]);
        if (!active) return;
        if (!draft) { router.replace("/become-a-seller"); return; }
        const selectedMarketplace = draft.intent === "reuse" ? "reuse" : "new-products";
        // The API serializes unset draft fields as null; keep the form's typed defaults.
        const draftData = Object.fromEntries(
          Object.entries(draft.data ?? {}).filter(([, value]) => value !== null),
        ) as Partial<SellerSetup>;
        const restoredSetup = { ...emptySellerSetup, ...draftData, sellerName: draftData.sellerName || personal?.fullName || session.fullName, phone: draftData.phone || personal?.phone || "", email: draftData.email || session.email, publicContact: draftData.publicContact || draftData.phone || "", identityDocumentsSubmitted: draft.documentsReceived, submittedAt: draft.submittedAt || undefined };
        setMarketplace(selectedMarketplace);
        setSetup(restoredSetup);
        setDocumentsReceived(draft.documentsReceived);
        setFrontPath(draft.frontPath);
        setBackPath(draft.backPath);
        setDraftVersion(draft.version);
        setCompleted(draft.status === "submitted");
        setNeedsCorrection(profile?.sellerAccess.identityStatus === "requires_changes");
        const firstIncompleteStep = calculateSellerCompletion(restoredSetup, draft.documentsReceived).missing[0]?.step;
        setStep(draft.status === "submitted" ? 3 : firstIncompleteStep !== undefined && draft.currentStep > firstIncompleteStep ? firstIncompleteStep : Math.min(3, Math.max(0, draft.currentStep)));
        setReady(true);
      } catch (cause) {
        if (!active) return;
        setNotice(cause instanceof Error ? cause.message : "The seller draft could not be loaded.");
        setReady(true);
      }
    });
    return () => { active = false; };
  }, [router]);

  const identityReady = Boolean(frontPath && backPath);
  const completion = useMemo(() => calculateSellerCompletion(setup, identityReady), [identityReady, setup]);
  const missingByKey = new Map(completion.missing.map((item) => [item.key, item]));
  const visibleErrors = Object.entries(errors).filter(([key]) =>
    missingByKey.has(key) ||
    (key === "cnicNumber" && !cnicPattern.test(sensitive.cnicNumber)) ||
    (key === "cnicFront" && !frontPath) ||
    (key === "cnicBack" && !backPath),
  );

  function update<K extends keyof SellerSetup>(key: K, value: SellerSetup[K]) {
    setSetup((current) => ({ ...current, [key]: value }));
    setErrors((current) => { const next = { ...current }; delete next[String(key)]; return next; });
    setCompleted(false);
    setNotice("");
  }

  function toggleDelivery(value: DeliveryOption) {
    update("deliveryOptions", setup.deliveryOptions.includes(value) ? setup.deliveryOptions.filter((item) => item !== value) : [...setup.deliveryOptions, value]);
  }

  async function changeDocument(side: "front" | "back", file: File | null) {
    if (documentBusy || saving || completed) return;
    setDocumentBusy(true);
    setNotice("");
    if (file) setSensitive((current) => ({ ...current, [side === "front" ? "cnicFront" : "cnicBack"]: file }));
    try {
      const path = file ? await uploadSellerDocument(file) : null;
      const nextFront = side === "front" ? path : frontPath;
      const nextBack = side === "back" ? path : backPath;
      const saved = await attachSellerDocuments(nextFront, nextBack, draftVersion);
      setFrontPath(nextFront);
      setBackPath(nextBack);
      setDraftVersion(saved.version);
      setDocumentsReceived(saved.documentsReceived);
      setSetup((current) => ({ ...current, identityDocumentsSubmitted: saved.documentsReceived }));
      setErrors((current) => { const next = { ...current }; delete next[side === "front" ? "cnicFront" : "cnicBack"]; return next; });
    } catch (cause) {
      setNotice(cause instanceof Error ? cause.message : "The private image could not be saved. Your previous image is unchanged.");
    } finally {
      setSensitive((current) => ({ ...current, [side === "front" ? "cnicFront" : "cnicBack"]: null }));
      setDocumentBusy(false);
    }
  }

  function validate() {
    const next: Record<string, string> = {};
    completion.missing.forEach((item) => { next[item.key] = `${item.label} is required.`; });
    if (!frontPath) next.cnicFront = "Upload the CNIC front image.";
    if (!backPath) next.cnicBack = "Upload the CNIC back image.";
    if (!cnicPattern.test(sensitive.cnicNumber)) next.cnicNumber = "Enter a CNIC in the format 12345-1234567-1.";
    if (setup.email && !emailPattern.test(setup.email.trim())) next.email = "Enter a valid email address.";
    if (setup.phone && !phonePattern.test(setup.phone.replace(/[\s-]/g, ""))) next.phone = "Enter a Pakistani mobile number such as 03001234567.";
    setErrors(next);
    return next;
  }

  async function saveDraft() {
    if (!draftVersion || saving || documentBusy) return;
    setSaving(true);
    try {
      const saved = await saveSellerDraft(setup, step, draftVersion);
      setDraftVersion(saved.version);
      setNotice("Draft saved to your account.");
    } catch (cause) {
      setNotice(cause instanceof Error ? cause.message : "Your draft could not be saved.");
    } finally { setSaving(false); }
  }
  async function continueToNextStep() {
    if (!draftVersion || saving || documentBusy) return;
    setSaving(true);
    setNotice("");
    try {
      const nextStep = Math.min(3, step + 1);
      const saved = await saveSellerDraft(setup, nextStep, draftVersion);
      setDraftVersion(saved.version);
      setStep(nextStep);
    } catch (cause) {
      setNotice(cause instanceof Error ? cause.message : "Your progress could not be saved.");
    } finally { setSaving(false); }
  }
  async function moveToStep(nextStep: number) {
    if (completed) { setStep(nextStep); return; }
    if (!draftVersion || saving || documentBusy) return;
    setSaving(true);
    setNotice("");
    try {
      const saved = await saveSellerDraft(setup, nextStep, draftVersion);
      setDraftVersion(saved.version);
      setStep(nextStep);
    } catch (cause) {
      setNotice(cause instanceof Error ? cause.message : "Your progress could not be saved.");
    } finally { setSaving(false); }
  }
  async function review() {
    if (saving || documentBusy) return;
    if (completed) { setStep(3); return; }
    const next = validate();
    if (Object.keys(next).length) { setStep(completion.missing[0]?.step ?? 0); window.setTimeout(() => summaryRef.current?.focus(), 0); return; }
    setSaving(true);
    try {
      const saved = await saveSellerDraft(setup, 3, draftVersion);
      setDraftVersion(saved.version);
      setStep(3);
    } catch (cause) {
      setNotice(cause instanceof Error ? cause.message : "The profile could not be saved for review.");
    } finally { setSaving(false); }
  }
  async function submit() {
    if (saving || documentBusy || !draftVersion) return;
    const nextErrors = validate();
    if (Object.keys(nextErrors).length) { window.setTimeout(() => summaryRef.current?.focus(), 0); return; }
    setSaving(true);
    setNotice("");
    try {
      const version = (await saveSellerDraft(setup, 3, draftVersion)).version;
      setDraftVersion(version);
      await submitSellerDraft(version, sensitive.cnicNumber);
      await syncAuthProfile();
      setSensitive({ cnicNumber: "", cnicFront: null, cnicBack: null });
      setCompleted(true);
      setNotice("Seller setup complete. Your seller workspace is now active.");
      router.push(marketplace === "reuse" ? "/dashboard/seller-center/reuse/categories" : "/dashboard/seller-center/new-products/categories");
    } catch (cause) {
      setNotice(cause instanceof Error ? cause.message : "Seller setup could not be submitted.");
    } finally { setSaving(false); }
  }
  async function revise() {
    setSaving(true);
    try {
      const reopened = await reopenSellerDraft();
      setDraftVersion(reopened.version);
      setCompleted(false);
      setNeedsCorrection(false);
      setStep(0);
      setNotice("Your correction draft is open. Update the requested information and complete setup again.");
    } catch (cause) { setNotice(cause instanceof Error ? cause.message : "The correction draft could not be opened."); }
    finally { setSaving(false); }
  }

  if (!ready) return <div className="route-loading">Loading Seller Center…</div>;
  if (!draftVersion) return <div className="store-state page-container" role="alert"><h1>Seller setup is unavailable</h1><p>{notice || "Your seller draft could not be loaded."}</p><button className="button button--primary" type="button" onClick={() => window.location.reload()}>Try again</button></div>;
  return <div className="seller-setup-page"><div className="page-container">
    <nav className="seller-back"><Link href="/dashboard">← Personal dashboard</Link></nav>
    <header className="seller-setup-hero"><div><p className="section-kicker">{marketplace === "reuse" ? "Reuse Seller Center" : "New Product Seller Center"}</p><h1>Set Up Your Seller Profile</h1><p>Add shared owner details and the store information for your {marketplace === "reuse" ? "Reuse" : "New Product"} marketplace.</p></div><div className={`setup-status ${completion.complete ? "is-complete" : ""}`}><span>Profile completion</span><strong>{completion.percentage}% · {completion.complete ? "Complete" : "In progress"}</strong><div className="setup-progress" aria-hidden="true"><i style={{ width: `${completion.percentage}%` }}/></div></div></header>
    <nav className="setup-stepper" aria-label="Seller profile progress">{steps.map((label, index) => <button key={label} type="button" className={step === index ? "is-current" : ""} aria-current={step === index ? "step" : undefined} disabled={saving || documentBusy} onClick={() => index === 3 && !completed ? void review() : void moveToStep(index)}><span>{index + 1}</span>{label}</button>)}</nav>
    {needsCorrection && <div className="setup-error-summary" role="status"><strong>Seller information requires corrections.</strong><p>Open your draft, update the requested details, and submit it again.</p><button className="button button--primary" type="button" disabled={saving} onClick={() => void revise()}>Revise seller setup</button></div>}
    {visibleErrors.length > 0 && <div className="setup-error-summary" ref={summaryRef} tabIndex={-1} role="alert"><strong>Please review the missing or invalid information.</strong><p>Select a field below to open its form step. Corrected fields disappear from this list.</p><ul>{visibleErrors.map(([key, message]) => <li key={key}><button type="button" onClick={() => setStep(missingByKey.get(key)?.step ?? 0)}>{message}</button></li>)}</ul></div>}
    <div className="setup-grid"><main>
      {step === 0 && <>
        <Panel title="Personal Information" description="Tell us who owns or represents this store."><fieldset className="seller-type-options"><legend>Seller Type</legend><label><input type="radio" checked={setup.sellerType === "individual"} onChange={() => update("sellerType", "individual")}/><span><strong>Individual</strong>Sell under your own name.</span></label><label><input type="radio" checked={setup.sellerType === "business"} onChange={() => update("sellerType", "business")}/><span><strong>Company / Business</strong>Sell as an owner or authorized representative.</span></label></fieldset><Fields><TextField id="sellerName" label="Owner / Representative Full Name" value={setup.sellerName} onChange={(value) => update("sellerName", value)} error={errors.sellerName}/></Fields></Panel>
        <Panel title="Contact Information" description="Use contact details where customers and CONFLUMIX can reach you."><Fields><TextField id="email" label="Email Address" type="email" value={setup.email} onChange={(value) => update("email", value)} error={errors.email}/><TextField id="phone" label="Phone Number" type="tel" value={setup.phone} onChange={(value) => update("phone", value)} error={errors.phone} placeholder="03001234567"/></Fields></Panel>
        <Panel title="Identity Documents" description="Provide your CNIC number and clear images of both sides."><div className="identity-fields"><TextField id="cnicNumber" label="CNIC Number" value={sensitive.cnicNumber} onChange={(value) => { setSensitive((current) => ({ ...current, cnicNumber: formatCnic(value) })); setErrors((current) => { const next = { ...current }; delete next.cnicNumber; return next; }); }} error={errors.cnicNumber} placeholder="12345-1234567-1" hint="Enter the 13 digits shown on your CNIC. Hyphens are added automatically; the number is not stored in the draft." inputMode="numeric" maxLength={15}/><div className="identity-uploads"><UploadField id="cnicFront" label="CNIC Front Image" file={sensitive.cnicFront} path={frontPath} error={errors.cnicFront} busy={documentBusy} disabled={documentBusy || saving || completed} onChange={(file) => changeDocument("front", file)}/><UploadField id="cnicBack" label="CNIC Back Image" file={sensitive.cnicBack} path={backPath} error={errors.cnicBack} busy={documentBusy} disabled={documentBusy || saving || completed} onChange={(file) => changeDocument("back", file)}/></div></div></Panel>
      </>}
      {step === 1 && <>
        <Panel title="Store Information" description="Create a clear, recognizable storefront for your products."><p>Store logo and banner uploads are unavailable until public media storage is configured. Your text details can still be saved.</p><Fields><TextField id="storeName" label="Store Name" value={setup.storeName} onChange={(value) => update("storeName", value)} error={errors.storeName}/><label className="setup-field is-wide" htmlFor="description">Store Description / About <span>Optional</span><textarea id="description" rows={5} maxLength={600} value={setup.description} onChange={(event) => update("description", event.target.value)}/><small>{setup.description.length}/600 characters</small></label></Fields></Panel>
        {setup.sellerType === "business" && <Panel title="Business Information" description="Provide the details customers need to understand your business."><Fields><TextField id="businessName" label="Company / Business Name" value={setup.businessName} onChange={(value) => update("businessName", value)} error={errors.businessName}/><SelectField id="businessType" label="Business Type" value={setup.businessType} onChange={(value) => update("businessType", value as SellerSetup["businessType"])} error={errors.businessType} options={[["retailer","Retailer"],["wholesaler","Wholesaler"],["manufacturer","Manufacturer"],["distributor","Distributor"],["other","Other"]]}/><TextField id="businessRepresentative" label="Owner / Authorized Representative Name" value={setup.sellerName} onChange={(value) => update("sellerName", value)}/><SelectField id="representativePosition" label="Representative Position" value={setup.representativePosition} onChange={(value) => update("representativePosition", value as SellerSetup["representativePosition"])} error={errors.representativePosition} options={[["owner","Owner"],["manager","Manager"],["authorized-representative","Authorized Representative"]]}/><TextField id="businessEmail" label="Business Email" type="email" value={setup.businessEmail} onChange={(value) => update("businessEmail", value)} error={errors.businessEmail}/><TextField id="businessPhone" label="Business Phone Number" type="tel" value={setup.businessPhone} onChange={(value) => update("businessPhone", value)} error={errors.businessPhone}/><TextField id="businessAddress" label="Business Address" value={setup.businessAddress} onChange={(value) => update("businessAddress", value)} error={errors.businessAddress}/></Fields></Panel>}
        <Panel title="Business Address" description="Add your store location and customer support number."><Fields><TextField id="storeAddress" label="Business / Store Address" value={setup.storeAddress} onChange={(value) => update("storeAddress", value)} error={errors.storeAddress}/><TextField id="city" label="City" value={setup.city} onChange={(value) => update("city", value)} error={errors.city}/><div><span>Geographic area</span><LocationSelector value={setup.locationId} onApply={location=>setSetup(old=>({...old,locationId:location?.id??null,clearLocation:!location}))}/><small>Select any relevant administrative area or settlement. Saved address text remains separate.</small></div><TextField id="locality" label="Area" value={setup.locality} onChange={(value) => update("locality", value)} error={errors.locality}/><TextField id="publicContact" label="Contact / Support Number" type="tel" value={setup.publicContact} onChange={(value) => update("publicContact", value)} error={errors.publicContact}/></Fields></Panel>
      </>}
      {step === 2 && <>
        <Panel title="Delivery & Returns" description="Choose how customers receive orders and explain your return policy."><fieldset className="preference-options"><legend>Delivery Options</legend>{[["pickup","Pickup"],["local-delivery","Local Delivery"],["shipping","Shipping"]].map(([value,label]) => <label key={value}><input type="checkbox" checked={setup.deliveryOptions.includes(value as DeliveryOption)} onChange={() => toggleDelivery(value as DeliveryOption)}/><span>{label}</span></label>)}{errors.deliveryOptions && <small>{errors.deliveryOptions}</small>}</fieldset><Fields><label className="setup-field is-wide" htmlFor="returnPolicy">Return / Exchange Policy<textarea id="returnPolicy" rows={5} value={setup.returnPolicy} onChange={(event) => update("returnPolicy", event.target.value)} aria-invalid={Boolean(errors.returnPolicy)}/>{errors.returnPolicy && <small className="field-error">{errors.returnPolicy}</small>}</label></Fields></Panel>
        <Panel title="Payment Preferences" description={`Choose the payment method you prefer for ${marketplace === "reuse" ? "RELAY transactions" : "TROVE orders"}.`}><Fields><SelectField id="paymentMethod" label="Preferred Payment Method" value={setup.paymentMethod} onChange={(value) => update("paymentMethod", value as PaymentMethod)} error={errors.paymentMethod} options={[["cash-on-delivery","Cash on delivery"],["bank-transfer","Bank transfer"],["cash-on-pickup","Cash on pickup"]]}/></Fields></Panel>
        <Panel title="Terms & Declaration" description="Review and accept both agreements to complete your profile."><div className="agreement-list"><label><input type="checkbox" checked={setup.termsAccepted} onChange={(event) => update("termsAccepted", event.target.checked)}/><span>I accept the <Link href="/terms">CONFLUMIX Terms &amp; Conditions</Link>.</span></label>{errors.termsAccepted && <small>{errors.termsAccepted}</small>}<label><input type="checkbox" checked={setup.declarationAccepted} onChange={(event) => update("declarationAccepted", event.target.checked)}/><span>{sellerDeclaration}</span></label>{errors.declarationAccepted && <small>{errors.declarationAccepted}</small>}</div></Panel>
      </>}
      {step === 3 && <Panel title="Review Your Information" description="Confirm your seller and store details before saving your profile.">{completed ? <div className="setup-ready"><strong>Your seller profile is complete.</strong><p>Your seller workspace is active. Continue with marketplace configuration and listing requirements.</p><Link className="button button--primary" href={marketplace === "reuse" ? "/dashboard/seller-center/reuse/categories" : "/dashboard/seller-center/new-products/categories"}>Open Shop Manager</Link></div> : completion.missing.length ? <div className="missing-list"><strong>{completion.missing.length} item{completion.missing.length === 1 ? "" : "s"} still needed</strong><ul>{completion.missing.map((item) => <li key={item.key}><button type="button" onClick={() => setStep(item.step)}>{item.label}</button></li>)}</ul></div> : <div className="setup-ready"><strong>Your information is ready.</strong><p>Submitting the validated profile activates your seller workspace automatically. This does not claim independent identity verification.</p></div>}<div className="trust-grid"><Trust label="Seller Type" value={setup.sellerType === "business" ? "Company / Business" : "Individual"}/><Trust label="Owner / Representative" value={setup.sellerName || "Not provided"}/><Trust label="Email Address" value={setup.email || "Not provided"}/><Trust label="Store Name" value={setup.storeName || "Not provided"}/><Trust label="Business / Store Address" value={setup.storeAddress || "Not provided"}/><Trust label="Marketplace" value={marketplace === "reuse" ? "RELAY" : "TROVE"}/><Trust label="Delivery Options" value={setup.deliveryOptions.length ? setup.deliveryOptions.map(titleCase).join(", ") : "Not provided"}/><Trust label="Preferred Payment Method" value={setup.paymentMethod ? titleCase(setup.paymentMethod) : "Not provided"}/><Trust label="CNIC number" value={completed ? "Submitted privately" : cnicPattern.test(sensitive.cnicNumber) ? `•••••-•••••••-${sensitive.cnicNumber.slice(-1)}` : "Re-enter before submission"}/><Trust label="Identity documents" value={documentsReceived ? "Both saved privately" : "Incomplete"}/></div><div className="identity-uploads"><UploadField id="reviewCnicFront" label="CNIC Front Image" file={sensitive.cnicFront} path={frontPath} readOnly/><UploadField id="reviewCnicBack" label="CNIC Back Image" file={sensitive.cnicBack} path={backPath} readOnly/></div>{!completed && <div className="review-actions"><button className="button button--secondary" type="button" onClick={saveDraft}>Save Draft</button><button className="button button--primary" type="button" onClick={submit} disabled={!completion.complete || saving || documentBusy}>{saving ? "Activating…" : "Complete setup and activate"}</button></div>}</Panel>}
      <div className="setup-navigation"><button className="button button--secondary" type="button" disabled={step === 0 || saving || documentBusy} onClick={() => void moveToStep(Math.max(0, step - 1))}>Back</button>{!completed && <button className="button button--secondary" type="button" onClick={saveDraft} disabled={saving || documentBusy}>{saving ? "Saving…" : "Save draft"}</button>}{step < 3 ? <button className="button button--primary" type="button" disabled={saving || documentBusy} onClick={() => step === 2 ? void review() : void continueToNextStep()}>{saving ? "Saving…" : "Continue"}</button> : !completed && <button className="button button--primary" type="button" onClick={submit} disabled={!completion.complete || saving || documentBusy}>{saving ? "Submitting…" : "Complete profile & continue"}</button>}</div>
    </main><aside className="setup-summary"><p className="section-kicker">Profile summary</p><h2>{setup.storeName || setup.sellerName || "Your seller profile"}</h2><Trust label="Seller Type" value={setup.sellerType === "business" ? "Company / Business" : "Individual"}/><Trust label="Marketplace" value={marketplace === "reuse" ? "RELAY" : "TROVE"}/><Trust label="Profile" value={completed ? "Submitted for review" : completion.complete ? "Ready to submit" : "In progress"}/><div className="summary-completion"><span>{completion.percentage}% complete</span><div><i style={{ width: `${completion.percentage}%` }}/></div></div><button className="button button--primary" type="button" onClick={review}>Review Profile</button>{completed && <Link href={marketplace === "reuse" ? "/dashboard/seller-center/reuse/categories" : "/dashboard/seller-center/new-products/categories"}>Open Shop Manager</Link>}</aside></div>
    {notice && <div className="product-toast" role="status">{notice}</div>}
  </div></div>;
}

function Panel({ title, description, children }: { title: string; description: string; children: React.ReactNode }) { return <section className="setup-panel"><div className="setup-panel__heading"><div><h2>{title}</h2></div><p>{description}</p></div>{children}</section>; }
function Fields({ children }: { children: React.ReactNode }) { return <div className="setup-fields">{children}</div>; }
function TextField({ id, label, value, onChange, error, hint, type = "text", placeholder, inputMode, maxLength }: { id: string; label: string; value: string; onChange: (value: string) => void; error?: string; hint?: string; type?: string; placeholder?: string; inputMode?: "numeric"; maxLength?: number }) { return <label className="setup-field" htmlFor={id}>{label}<input id={id} type={type} value={value} placeholder={placeholder} inputMode={inputMode} maxLength={maxLength} onChange={(event) => onChange(event.target.value)} aria-invalid={Boolean(error)} aria-describedby={error || hint ? `${id}-message` : undefined}/>{(error || hint) && <small id={`${id}-message`} className={error ? "field-error" : ""}>{error || hint}</small>}</label>; }
function SelectField({ id, label, value, onChange, error, options }: { id: string; label: string; value: string; onChange: (value: string) => void; error?: string; options: string[][] }) { return <label className="setup-field" htmlFor={id}>{label}<ThemeSelect id={id} value={value} onChange={(event) => onChange(event.target.value)} aria-invalid={Boolean(error)}><option value="">Choose an option</option>{options.map(([optionValue,label]) => <option value={optionValue} key={optionValue}>{label}</option>)}</ThemeSelect>{error && <small className="field-error">{error}</small>}</label>; }
function UploadField({ id, label, file, path, onChange, error, busy = false, disabled = false, readOnly = false }: {
  id: string; label: string; file: File | null; path: string | null;
  onChange?: (file: File | null) => Promise<void>; error?: string; busy?: boolean; disabled?: boolean; readOnly?: boolean;
}) {
  const [localError, setLocalError] = useState("");
  const [preview, setPreview] = useState("");
  const [loading, setLoading] = useState(false);
  const [retry, setRetry] = useState(0);
  useEffect(() => {
    let active = true;
    let objectUrl = "";
    void Promise.resolve().then(async () => {
      if (!active) return;
      setPreview("");
      setLocalError("");
      setLoading(Boolean(path && !file));
      try {
        const blob = file ?? (path ? await downloadSellerDocument(path) : null);
        if (!active || !blob) return;
        objectUrl = URL.createObjectURL(blob);
        setPreview(objectUrl);
      } catch {
        if (active) setLocalError("The private image could not be loaded. Try again.");
      } finally {
        if (active) setLoading(false);
      }
    });
    return () => { active = false; if (objectUrl) URL.revokeObjectURL(objectUrl); };
  }, [file, path, retry]);
  function choose(event: ChangeEvent<HTMLInputElement>) {
    const selected = event.target.files?.[0] ?? null;
    event.target.value = "";
    if (!selected) return;
    setLocalError("");
    if (!imageTypes.includes(selected.type) || selected.size < 1 || selected.size > maxImageBytes) {
      setLocalError("Choose a JPEG, PNG, or WebP image no larger than 5 MB.");
      return;
    }
    void onChange?.(selected);
  }
  return <div className="setup-upload is-private"><label htmlFor={readOnly ? undefined : id}>{label}</label><div className="setup-upload__preview" role="status">{preview ? <Image src={preview} alt={`${label} preview`} fill unoptimized sizes="280px" onError={() => { setPreview(""); setLocalError("The image could not be displayed. Try again."); }}/> : <span>{loading ? "Loading private image…" : localError ? "Preview unavailable" : path ? "Loading private image…" : "No document selected"}</span>}</div>{!readOnly && <><input id={id} type="file" accept="image/jpeg,image/png,image/webp" onChange={choose} disabled={disabled}/><div><label className="button button--secondary" htmlFor={id} aria-disabled={disabled}>{path || file ? "Replace" : "Select image"}</label>{(path || file) && <button type="button" disabled={disabled} onClick={() => void onChange?.(null)}>Remove</button>}</div></>}{localError && <div role="alert"><small className="field-error">{localError}</small>{path && <button type="button" onClick={() => setRetry((value) => value + 1)}>Retry preview</button>}</div>}{!localError && <small className={error ? "field-error" : ""}>{error || (busy ? "Saving private image…" : "JPEG, PNG or WebP · Maximum 5 MB")}</small>}</div>;
}
function Trust({ label, value }: { label: string; value: string }) { return <div className="summary-row"><span>{label}</span><strong>{value}</strong></div>; }
function titleCase(value: string) { return value.split("-").map((item) => item.charAt(0).toUpperCase() + item.slice(1)).join(" "); }
