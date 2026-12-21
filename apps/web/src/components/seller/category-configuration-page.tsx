"use client";
import {DynamicAttributeField} from "@/components/system/dynamic-attribute-fields";
import {attributeSpec} from "@/services/attribute-contract";
import {measurementUnits} from "@/services/measurement-units";
import {confirmAction} from "@/components/system/feedback-provider";
import {ThemeSelect} from "@/components/system/theme-select";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useCallback, useEffect, useMemo, useState } from "react";
import { getCategoryConfiguration, saveCategoryConfiguration } from "@/services/category-configuration";
import type { CategoryAttribute, CategoryConfigurationResponse, SellerCustomAttribute, TaxonomyCategory } from "@/types/category-configuration";

type AttributeDraft = { id?: string; label: string; dataType: string; unit: string; isRequired: boolean; options: string; targetId?:string; validation?:Record<string,unknown>|null };
const emptyAttribute: AttributeDraft = { label: "", dataType: "text", unit: "", isRequired: false, options: "" };

export function CategoryConfigurationPage({ mode = "trove" }: { mode?: "trove" | "reuse" }) {
  const router = useRouter();
  const [model, setModel] = useState<CategoryConfigurationResponse | null>(null);
  const [selectedParentId, setSelectedParentId] = useState("");
  const [query, setQuery] = useState("");
  const [customScopeId,setCustomScopeId]=useState("");
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [dirty, setDirty] = useState(false);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [dialog, setDialog] = useState<AttributeDraft | null>(null);
  const [categoryDialog, setCategoryDialog] = useState<"root" | "subcategory" | null>(null);

  const load = useCallback(async () => {
    setLoading(true); setError("");
    try {
      const response = await getCategoryConfiguration(mode);
      setModel(response);
      setSelectedParentId((current) => current || response.taxonomy[0]?.id || "");
      setDirty(false);
    } catch (cause) { setError(cause instanceof Error ? cause.message : "Category settings could not be loaded."); }
    finally { setLoading(false); }
  }, [mode]);
  useEffect(() => {
    const timer = window.setTimeout(() => { void load(); }, 0);
    return () => window.clearTimeout(timer);
  }, [load]);

  const customParent=model?.configuration.customCategories.find(item=>item.id===selectedParentId);
  const selectedParent:TaxonomyCategory|undefined = model?.taxonomy.find((item) => item.id === selectedParentId)??(customParent?{id:customParent.id,parentId:null,name:customParent.name,slug:"",sortOrder:customParent.sortOrder,attributes:[],children:[]}:undefined);
  const selectedIds = useMemo(() => new Set([...(model?.configuration.categoryIds??[]),...(model?.configuration.customCategories.map(item=>item.id)??[])]), [model]);
  const selectedAttributeIds = useMemo(() => new Set(model?.configuration.attributeIds ?? []), [model]);
  const visibleTaxonomy = useMemo(() => {
    const normalized = query.trim().toLocaleLowerCase();
    if (!normalized) return model?.taxonomy ?? [];
    return (model?.taxonomy ?? []).filter((category) => category.name.toLocaleLowerCase().includes(normalized) || (mode === "trove" && category.children.some((child) => child.name.toLocaleLowerCase().includes(normalized))));
  }, [mode, model, query]);

  function updateConfiguration(updater: (value: CategoryConfigurationResponse["configuration"]) => CategoryConfigurationResponse["configuration"]) {
    setModel((current) => current ? { ...current, configuration: updater(current.configuration) } : current);
    setDirty(true); setError(""); setNotice("");
  }
  function toggleParent(category: TaxonomyCategory) {
    if(model?.configuration.customCategories.some(item=>item.id===category.id))return;
    updateConfiguration((configuration) => {
      const active = configuration.categoryIds.includes(category.id);
      const childIds = new Set(category.children.map((child) => child.id));
      const attributeIds = new Set([...category.attributes, ...category.children.flatMap((child) => child.attributes)].map((attribute) => attribute.id));
      return { ...configuration, completedAt: null,
        categoryIds: active ? configuration.categoryIds.filter((id) => id !== category.id && !childIds.has(id)) : [...configuration.categoryIds, category.id],
        attributeIds: active ? configuration.attributeIds.filter((id) => !attributeIds.has(id)) : mode === "reuse" ? [...new Set([...configuration.attributeIds, ...category.attributes.map((attribute) => attribute.id)])] : configuration.attributeIds };
    });
  }
  function toggleSubcategory(category: TaxonomyCategory) {
    if (!selectedParent || !selectedIds.has(selectedParent.id)) return;
    updateConfiguration((configuration) => ({ ...configuration, completedAt: null,
      categoryIds: configuration.categoryIds.includes(category.id) ? configuration.categoryIds.filter((id) => id !== category.id) : [...configuration.categoryIds, category.id] }));
  }
  function toggleAttribute(attribute: CategoryAttribute) {
    updateConfiguration((configuration) => ({ ...configuration, completedAt: null,
      attributeIds: configuration.attributeIds.includes(attribute.id) ? configuration.attributeIds.filter((id) => id !== attribute.id) : [...configuration.attributeIds, attribute.id] }));
  }
  function saveCustomAttribute(draft: AttributeDraft) {
    if (!selectedParent) return;
    const label = draft.label.trim();
    if (!label) { setError("Enter an attribute name."); return; }
    const options = draft.options.split(",").map((value) => value.trim()).filter(Boolean);
    const uniqueOptions = [...new Map(options.map((value) => [value.toLocaleLowerCase(), value])).values()];
    if ((draft.dataType === "single_choice" || draft.dataType === "multi_choice") && uniqueOptions.length < 2) { setError("Selection attributes require at least two unique options."); return; }
    const targetId=draft.targetId||selectedParent.id;
    const customTarget=model?.configuration.customCategories.some(item=>item.id===targetId)??false;
    if(!selectedIds.has(targetId)){setError("Choose an enabled category for this field.");return;}
    const measurement=["measurement","dimensions","range"].includes(draft.dataType);
    if(measurement&&!measurementUnits.some(unit=>unit.symbol===draft.unit)){setError("Choose a supported measurement unit.");return;}
    const storageType:SellerCustomAttribute["dataType"]=draft.dataType==="integer"||draft.dataType==="decimal"||draft.dataType==="number"?"number":draft.dataType==="boolean"||draft.dataType==="single_choice"||draft.dataType==="multi_choice"?draft.dataType:"text";
    const typed={version:1,type:draft.dataType==="number"?"decimal":draft.dataType,...(measurement?{units:[draft.unit],minimum:0}:{}),...(draft.dataType==="dimensions"?{components:["length","width","height"]}:{}),...(["single_choice","multi_choice"].includes(draft.dataType)?{options:uniqueOptions}:{})};
    if (model?.configuration.customAttributes.some((item) => item.id !== draft.id && (item.categoryId === targetId||item.customCategoryId===targetId) && item.label.toLocaleLowerCase() === label.toLocaleLowerCase())) {
      setError("Use a unique custom attribute name for this category."); return;
    }
    updateConfiguration((configuration) => {
      const next: SellerCustomAttribute = { id: draft.id ?? crypto.randomUUID(), categoryId: customTarget?null:targetId, customCategoryId:customTarget?targetId:null,
        key: label.toLocaleLowerCase().replace(/[^a-z0-9]+/g, "_").replace(/^_|_$/g, ""), label, dataType: storageType,
        unit: draft.unit.trim() || null, isRequired: draft.isRequired,
        allowedValues: draft.dataType === "single_choice" || draft.dataType === "multi_choice" ? uniqueOptions : null,
        validation: {...draft.validation,typed}, sortOrder: draft.id ? configuration.customAttributes.find((item) => item.id === draft.id)?.sortOrder ?? 0 : configuration.customAttributes.length };
      return { ...configuration, completedAt: null, customAttributes: draft.id ? configuration.customAttributes.map((item) => item.id === draft.id ? next : item) : [...configuration.customAttributes, next] };
    });
    setDialog(null);
  }
  async function removeCustomAttribute(attribute: SellerCustomAttribute) {
    if (!await confirmAction(`Remove “${attribute.label}” from future listing forms?`)) return;
    updateConfiguration((configuration) => ({ ...configuration, completedAt: null, customAttributes: configuration.customAttributes.filter((item) => item.id !== attribute.id) }));
  }
  function addCustomCategory(name: string, description: string) {
    const normalized = name.trim();
    if (!normalized) { setError("Enter a custom category name."); return; }
    const parentCategoryId = categoryDialog === "subcategory"&&!customParent ? selectedParent?.id ?? null : null;
    const parentCustomCategoryId=categoryDialog==="subcategory"&&customParent?customParent.id:null;
    if (model?.configuration.customCategories.some((item) => item.parentCategoryId === parentCategoryId && item.parentCustomCategoryId===parentCustomCategoryId && item.name.toLocaleLowerCase() === normalized.toLocaleLowerCase())) {
      setError("Use a unique custom category name in this scope."); return;
    }
    updateConfiguration((configuration) => ({ ...configuration, completedAt: null,
      customCategories: [...configuration.customCategories, { id: crypto.randomUUID(), parentCategoryId,
        parentCustomCategoryId, name: normalized, description: description.trim() || null,
        sortOrder: configuration.customCategories.length }] }));
    setCategoryDialog(null);
  }
  async function removeCustomCategory(id: string) {
    if (!await confirmAction("Remove this store-specific category from future configuration?")) return;
    updateConfiguration(configuration=>{
      const removed=new Set([id]);let expanded=true;
      while(expanded){expanded=false;for(const category of configuration.customCategories)if(category.parentCustomCategoryId&&removed.has(category.parentCustomCategoryId)&&!removed.has(category.id)){removed.add(category.id);expanded=true;}}
      return {...configuration,completedAt:null,customCategories:configuration.customCategories.filter(category=>!removed.has(category.id)),customAttributes:configuration.customAttributes.filter(field=>!field.customCategoryId||!removed.has(field.customCategoryId))};
    });
  }

  async function persist(complete: boolean) {
    if (!model || saving) return;
    if (complete && (mode === "trove" ? !model.taxonomy.some((parent) => parent.children.some((child) => selectedIds.has(child.id))) : !model.configuration.categoryIds.length)) { setError("Select at least one category before continuing to Shop Manager."); return; }
    setSaving(true); setError(""); setNotice("");
    try {
      const response = await saveCategoryConfiguration({ version: model.configuration.version, complete,
        categoryIds: model.configuration.categoryIds, attributeIds: model.configuration.attributeIds,
        customCategories: model.configuration.customCategories, customAttributes: model.configuration.customAttributes }, mode);
      setModel({ ...model, configuration: { ...model.configuration, version: response.version, completedAt: response.completedAt } });
      setDirty(false); setNotice(complete ? "Category configuration saved. Opening Shop Manager…" : "Draft category configuration saved.");
      if (complete) router.push(mode === "reuse" ? "/dashboard/reuse" : "/dashboard/new-products");
    } catch (cause) { setError(cause instanceof Error ? cause.message : "The configuration could not be saved."); }
    finally { setSaving(false); }
  }

  if (loading) return <div className="route-loading" role="status" aria-live="polite">Loading saved {mode === "reuse" ? "RELAY" : "TROVE"} categories…</div>;
  if (!model) return <div className="category-config-page"><div className="page-container"><div className="system-state system-state--error" role="alert">
    <h1>Category configuration is unavailable</h1><p>{error}</p><button className="button button--primary" type="button" onClick={() => void load()}>Try again</button>
  </div></div></div>;

  const selectedChildren = mode === "trove" ? selectedParent?.children.filter((child) => selectedIds.has(child.id)) ?? [] : [];
  const availableAttributes = selectedChildren.flatMap((child) => child.attributes.map((attribute) => ({ attribute, child })));
  const fieldScopes=[...model.taxonomy.flatMap(parent=>[parent,...parent.children]).filter(node=>selectedIds.has(node.id)),...model.configuration.customCategories];
  const activeCustomScope=fieldScopes.some(node=>node.id===customScopeId)?customScopeId:selectedParent?.id??"";
  const parentCustomAttributes=model.configuration.customAttributes.filter(field=>field.categoryId===activeCustomScope||field.customCategoryId===activeCustomScope);
  const selectedSubcategoryCount = model.taxonomy.reduce((count, parent) => count + parent.children.filter((child) => selectedIds.has(child.id)).length, 0);

  return <div className="category-config-page"><div className="page-container">
    <nav className="seller-back"><Link href={mode === "reuse" ? "/dashboard/reuse" : "/dashboard/new-products"}>← {mode === "reuse" ? "RELAY" : "TROVE"} Shop Manager</Link></nav>
    <header className="category-config-hero"><div><p className="section-kicker">{mode === "reuse" ? "RELAY" : "TROVE"} Seller Center</p><h1>Categories &amp; attributes</h1>
      <p>Select the catalogue areas your store serves and configure structured listing fields. Changes are private to your store.</p></div>
      <div className="category-metrics" aria-label="Configuration summary"><span><strong>{model.configuration.categoryIds.filter((id) => model.taxonomy.some((parent) => parent.id === id)).length}</strong>Categories</span>{mode === "trove" && <span><strong>{selectedSubcategoryCount}</strong>Subcategories</span>}</div>
    </header>
    {error && <div className="config-feedback config-feedback--error" role="alert"><strong>Review these changes</strong><span>{error}</span></div>}
    {notice && <div className="config-feedback config-feedback--success" role="status"><strong>Saved</strong><span>{notice}</span></div>}
    <div className="category-config-layout" aria-busy={saving}>
      <aside className="category-selector"><label className="category-search"><span>Search categories</span><span className="category-search__control">
        <svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="11" cy="11" r="6.5"/><path d="m16 16 4 4"/></svg><input type="search" value={query} onChange={(event) => setQuery(event.target.value)} placeholder={mode === "reuse" ? "Category" : "Category or subcategory"} />
      </span></label><div>{visibleTaxonomy.map((category) => <button key={category.id} type="button" className={selectedParentId === category.id ? "is-selected" : ""} onClick={() => {setSelectedParentId(category.id);setCustomScopeId("");}}>
        <input tabIndex={-1} type="checkbox" checked={selectedIds.has(category.id)} readOnly/><span>{category.name}</span>{mode === "trove" && <small>{category.children.length} subcategories</small>}
      </button>)}{model.configuration.customCategories.filter((item) => !item.parentCategoryId && !item.parentCustomCategoryId).map((item) => <article className="custom-category-item" key={item.id}><button type="button" className="text-action" onClick={()=>{setSelectedParentId(item.id);setCustomScopeId(item.id);}}><strong>{item.name}</strong><small>Store-specific category</small></button><button type="button" aria-label={`Remove ${item.name}`} onClick={() => removeCustomCategory(item.id)}>×</button></article>)}</div>
      <button className="button button--secondary" type="button" onClick={() => setCategoryDialog("root")}>Add custom category</button></aside>
      <main className="attribute-config">{selectedParent && <>
        <section><div className="attribute-config__top"><div><p className="section-kicker">Catalogue category</p><h2>{selectedParent.name}</h2></div>
          <label className="enable-switch"><input type="checkbox" checked={selectedIds.has(selectedParent.id)} disabled={Boolean(customParent)} onChange={() => toggleParent(selectedParent)}/><span>{selectedIds.has(selectedParent.id) ? "Enabled" : "Enable category"}</span></label></div>
          {mode === "trove" && <><p className="configuration-hint">Parent fields are inherited automatically. Choose one or more subcategories to add their specific fields.</p><h3>Subcategories</h3>
          <div className="subcategory-grid">{selectedParent.children.map((child) => <label key={child.id}><input type="checkbox" disabled={!selectedIds.has(selectedParent.id)} checked={selectedIds.has(child.id)} onChange={() => toggleSubcategory(child)}/><span>{child.name}</span></label>)}
            {model.configuration.customCategories.filter((item) => (item.parentCategoryId === selectedParent.id||item.parentCustomCategoryId===selectedParent.id)).map((item) => <div className="custom-subcategory-row" key={item.id}><span>{item.name}<small>Custom</small></span><button type="button" aria-label={`Remove ${item.name}`} onClick={() => removeCustomCategory(item.id)}>×</button></div>)}</div>
          <button className="text-action" type="button" disabled={!selectedIds.has(selectedParent.id)} onClick={() => setCategoryDialog("subcategory")}>+ Add store-specific subcategory</button></>}
        </section>
        <section><div className="attribute-config__top"><div><p className="section-kicker">Structured product data</p><h2>Listing fields</h2></div><span className="template-badge">{mode === "reuse" ? selectedParent.attributes.filter((attribute) => selectedAttributeIds.has(attribute.id)).length + parentCustomAttributes.length : selectedParent.attributes.length + availableAttributes.filter(({ attribute }) => selectedAttributeIds.has(attribute.id)).length + parentCustomAttributes.length} fields</span></div>
          {!selectedIds.has(selectedParent.id) && mode === "trove" ? <div className="listing-empty">Enable this category to configure its listing fields.</div> : <>{mode === "reuse" && !selectedIds.has(selectedParent.id) && <p className="configuration-hint">These are the standard fields for {selectedParent.name}. Enable the category to use it in RELAY listings.</p>}<div className={`attribute-builder ${mode === "reuse" ? "attribute-builder--parent-only" : ""}`}>
            {mode === "trove" && <div><h3>Optional subcategory fields</h3><p>Select fields that apply to your catalogue. Required standard fields remain enforced by the backend.</p>
            <div className="attribute-choice-list">{availableAttributes.length ? availableAttributes.map(({ attribute, child }) => <button key={`${child.id}-${attribute.id}`} type="button" aria-pressed={selectedAttributeIds.has(attribute.id)} className={selectedAttributeIds.has(attribute.id) ? "is-manual" : ""} onClick={() => toggleAttribute(attribute)}><span>{attribute.label}</span><small>{child.name}{attribute.unit ? ` · ${attribute.unit}` : ""}</small></button>) : <p className="listing-empty">Select a subcategory to see its structured fields.</p>}</div></div>}
            <div className="custom-attribute-manager"><div><h3>Store-specific fields</h3><p>These fields apply only to your {mode === "reuse" ? "RELAY" : "TROVE"} configuration.</p></div><button className="button button--secondary" type="button" onClick={() => setDialog({...emptyAttribute,targetId:activeCustomScope})}>Add custom attribute</button>
              <label>Field scope<ThemeSelect value={activeCustomScope} onChange={event=>setCustomScopeId(event.target.value)}>{fieldScopes.map(node=><option key={node.id} value={node.id}>{node.name}</option>)}</ThemeSelect></label>{parentCustomAttributes.map((attribute) => <article key={attribute.id}><div><strong>{attribute.label}</strong><span>{attribute.dataType.replace("_", " ")}{attribute.isRequired ? " · Required" : ""}</span></div><div><button type="button" onClick={() => setDialog({ id: attribute.id, label: attribute.label, dataType: typeof (attribute.validation?.typed as {type?:unknown}|undefined)?.type==="string"?String((attribute.validation!.typed as {type:string}).type):attribute.dataType,targetId:attribute.customCategoryId??attribute.categoryId??undefined,validation:attribute.validation,unit: attribute.unit ?? "", isRequired: attribute.isRequired, options: attribute.allowedValues?.join(", ") ?? "" })}>Edit</button><button type="button" onClick={() => removeCustomAttribute(attribute)}>Remove</button></div></article>)}</div>
          {mode === "reuse" ? <div className="relay-attribute-picker"><div><h3>Category attributes</h3><p>Choose the fields you want on your RELAY listing form. You can add a removed field again at any time.</p></div><div className="relay-attribute-picker__list">{selectedParent.attributes.map((attribute) => <label key={attribute.id}><input type="checkbox" checked={selectedAttributeIds.has(attribute.id)} disabled={!selectedIds.has(selectedParent.id)} onChange={() => toggleAttribute(attribute)}/><span><strong>{attribute.label}</strong><small>{attribute.dataType === "number" ? "Number" : "Text"}</small></span></label>)}</div></div> : <div className="live-form-preview"><h3>Inherited parent fields</h3><p>Standard reference fields cannot be edited by sellers.</p>{selectedParent.attributes.map((attribute) => <PreviewField key={attribute.id} attribute={attribute} source="Parent"/>)}{availableAttributes.filter(({ attribute }) => selectedAttributeIds.has(attribute.id)).map(({ attribute }) => <PreviewField key={attribute.id} attribute={attribute} source="Subcategory"/>)}</div>}</div></>}
        </section>
      </>}</main>
    </div>
    <div className="configuration-actions"><span className="save-state" role="status">{saving ? "Saving securely…" : dirty ? "Unsaved changes" : model.configuration.completedAt ? "Configuration complete" : "Draft saved"}</span>
      <button className="button button--secondary" type="button" disabled={saving || !dirty} onClick={() => void persist(false)}>Save draft</button><button className="button button--primary" type="button" disabled={saving} onClick={() => void persist(true)}>{saving ? "Saving…" : "Save and open Shop Manager"}</button>
    </div>
  </div>{dialog && <AttributeDialog scopes={fieldScopes} draft={dialog} onClose={() => setDialog(null)} onSave={saveCustomAttribute}/>} {categoryDialog && <CustomCategoryDialog title={categoryDialog === "root" ? "Add custom category" : `Add subcategory to ${selectedParent?.name ?? "category"}`} onClose={() => setCategoryDialog(null)} onSave={addCustomCategory}/>}</div>;
}

function PreviewField({ attribute, source }: { attribute: CategoryAttribute; source: "Parent" | "Subcategory" }) {
  return <div className={`preview-field source-${source.toLocaleLowerCase()}`}><small>{source}</small><DynamicAttributeField definition={attributeSpec(attribute)} value={null} onChange={()=>{}} disabled/></div>;
}

function AttributeDialog({scopes, draft: initial, onClose, onSave }: {scopes:{id:string;name:string}[]; draft: AttributeDraft; onClose: () => void; onSave: (draft: AttributeDraft) => void }) {
  const [draft, setDraft] = useState(initial);
  return <div className="listing-preview-backdrop" role="dialog" aria-modal="true" aria-labelledby="custom-attribute-title"><section className="custom-dialog">
    <button type="button" onClick={onClose} aria-label="Close dialog">×</button><h2 id="custom-attribute-title">{draft.id ? "Edit custom attribute" : "Add custom attribute"}</h2>
    <label>Applies to<ThemeSelect value={draft.targetId??""} onChange={event=>setDraft({...draft,targetId:event.target.value})}>{scopes.map(scope=><option key={scope.id} value={scope.id}>{scope.name}</option>)}</ThemeSelect></label><label>Attribute name<input autoFocus maxLength={80} value={draft.label} onChange={(event) => setDraft({ ...draft, label: event.target.value })}/></label>
    <label>Input type<ThemeSelect value={draft.dataType} onChange={(event) => setDraft({ ...draft, dataType: event.target.value as AttributeDraft["dataType"] })}><option value="text">Text</option>{draft.dataType==="number"&&<option value="number">Number (existing format)</option>}<option value="decimal">Decimal number</option><option value="integer">Whole number</option><option value="measurement">Measurement and unit</option><option value="dimensions">Dimensions</option><option value="range">Measurement range</option><option value="date">Date</option><option value="datetime">Date and time</option><option value="url">URL</option><option value="boolean">Yes / No</option><option value="single_choice">Single select</option><option value="multi_choice">Multi select</option></ThemeSelect></label>
    {["measurement","dimensions","range"].includes(draft.dataType)&&<label>Measurement unit<ThemeSelect value={draft.unit} onChange={event=>setDraft({...draft,unit:event.target.value})}><option value="">Choose a supported unit</option>{measurementUnits.map(unit=><option key={unit.symbol} value={unit.symbol}>{unit.symbol} · {unit.dimension.replaceAll("_"," ")}</option>)}</ThemeSelect></label>}
    {(draft.dataType === "single_choice" || draft.dataType === "multi_choice") && <label>Options<textarea rows={3} value={draft.options} onChange={(event) => setDraft({ ...draft, options: event.target.value })} placeholder="Separate at least two options with commas"/></label>}
    <label className="checkbox-row"><input type="checkbox" checked={draft.isRequired} onChange={(event) => setDraft({ ...draft, isRequired: event.target.checked })}/>Required on listings</label>
    <div><button className="button button--secondary" type="button" onClick={onClose}>Cancel</button><button className="button button--primary" type="button" onClick={() => onSave(draft)}>{draft.id ? "Save changes" : "Add attribute"}</button></div>
  </section></div>;
}

function CustomCategoryDialog({ title, onClose, onSave }: { title: string; onClose: () => void; onSave: (name: string, description: string) => void }) {
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  return <div className="listing-preview-backdrop" role="dialog" aria-modal="true" aria-labelledby="custom-category-title"><section className="custom-dialog">
    <button type="button" onClick={onClose} aria-label="Close dialog">×</button><h2 id="custom-category-title">{title}</h2>
    <label>Name<input autoFocus maxLength={80} value={name} onChange={(event) => setName(event.target.value)}/></label>
    <label>Description <em>Optional</em><textarea rows={3} maxLength={300} value={description} onChange={(event) => setDescription(event.target.value)}/></label>
    <p className="configuration-hint">This label belongs only to your store and does not change the shared TROVE catalogue.</p>
    <div><button className="button button--secondary" type="button" onClick={onClose}>Cancel</button><button className="button button--primary" type="button" onClick={() => onSave(name, description)}>Add category</button></div>
  </section></div>;
}
