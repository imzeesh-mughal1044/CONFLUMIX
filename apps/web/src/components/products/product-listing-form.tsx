"use client";
import {ListingSpecificationsEditor} from "./listing-specifications-editor";
import {authoringCategories,authoringAttributes,categoryAncestry,resolveAuthoringCategory} from "@/services/trove-authoring-categories";
import {DynamicAttributeField} from "@/components/system/dynamic-attribute-fields";
import {attributeSpec,attributeCaption,attributeInputValue} from "@/services/attribute-contract";
import {LocationSelector} from "@/components/system/location-selector";
import {confirmAction} from "@/components/system/feedback-provider";
import {ThemeSelect} from "@/components/system/theme-select";

import Image from "next/image";
import Link from "next/link";
import {
  ChangeEvent,
  DragEvent,
  FormEvent,
  useEffect,
  useMemo,
  useRef,
  useState,
} from "react";
import { useRouter } from "next/navigation";
import { products } from "@/data/products";
import {
  emptyListing,
  listingFromProduct,
  currentSeller,
  readStoredListings,
  validateListing,
} from "@/services/product-listings";
import type {
  ListingErrors,
  ListingFormData,
  ListingImage,
} from "@/types/product-listing";
import type { Product } from "@/types/products";
import { PublicShell } from "@/components/public/public-shell";
import { Icon } from "@/components/public/icons";
import { ShopSectionSelector } from "@/components/seller/shop-section-selector";
import { getProduct, productToListing, saveProduct } from "@/services/product-api";
import { getCategoryConfiguration } from "@/services/category-configuration";
import { getOwnStore, type SellerStore } from "@/lib/seller-api";
import { getAuthClient } from "@/lib/auth";
import type { CategoryConfigurationResponse } from "@/types/category-configuration";

const money = new Intl.NumberFormat("en-PK", {
  style: "currency",
  currency: "PKR",
  maximumFractionDigits: 0,
});
const imageTypes = ["image/jpeg", "image/png", "image/webp"];
const maxImageBytes = 5 * 1024 * 1024;

export function ProductListingForm({
  mode,
  product,
  identifier,
}: {
  mode: "create" | "edit";
  product?: Product;
  identifier?: string;
}) {
  const router = useRouter();
  const [data, setData] = useState<ListingFormData>(() =>
    product ? listingFromProduct(product) : emptyListing,
  );
  const [initial, setInitial] = useState("");
  const [errors, setErrors] = useState<ListingErrors>({});
  const [imageError, setImageError] = useState("");
  const [previewOpen, setPreviewOpen] = useState(false);
  const [notice, setNotice] = useState("");
  const [ready, setReady] = useState(false);
  const [missing, setMissing] = useState(false);
  const [categoryConfiguration, setCategoryConfiguration] = useState<CategoryConfigurationResponse | null>(null);
  const [store, setStore] = useState<SellerStore | null>(null);
  const [setupError, setSetupError] = useState("");
  const [tagInput, setTagInput] = useState("");
  const [draggedImageId, setDraggedImageId] = useState<string | null>(null);
  const [dragTargetId, setDragTargetId] = useState<string | null>(null);
  const summaryRef = useRef<HTMLDivElement>(null);
  const fileRef = useRef<HTMLInputElement>(null);
  const savingRef = useRef(false);
  const [saving, setSaving] = useState(false);
  const [recoverableDraft, setRecoverableDraft] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    const load = async () => {
      try {
        const [configuration, ownStore] = await Promise.all([getCategoryConfiguration(), getOwnStore()]);
        if (cancelled) return;
        setCategoryConfiguration(configuration);
        setStore(ownStore);
      } catch (error) {
        if (cancelled) return;
        setSetupError(error instanceof Error ? error.message : "Seller information could not be loaded.");
      }
      let loaded = product ? listingFromProduct(product) : emptyListing;
      if (mode === "edit") {
        try {
          if (!identifier) throw new Error("Missing product identifier.");
          loaded = await productToListing(await getProduct(identifier));
        } catch {
          const stored = readStoredListings().find((item) => item.id === (product?.id ?? identifier));
          if (stored) loaded = stored;
          else {
          setMissing(true);
          setReady(true);
          return;
          }
        }
      }
      if (cancelled) return;
      setData(loaded);
      setTagInput("");
      setInitial(JSON.stringify(loaded));
      setReady(true);
      if (mode === "create") {
        try {
          const user = (await getAuthClient().auth.getUser()).data.user;
          const pending = user ? sessionStorage.getItem(`conflumix:trove:pending:${user.id}`) : null;
          if (pending && /^[0-9a-f-]{36}$/i.test(pending)) {
            const found = await getProduct(pending);
            if (!cancelled && found.status === "draft") setRecoverableDraft(found.id);
          }
        } catch { /* A recovery hint never blocks a new listing. */ }
      }
    };
    void load();
    return () => { cancelled = true; };
  }, [identifier, mode, product]);

  const dirty = ready && JSON.stringify(data) !== initial;
  const categoryNodes=useMemo(()=>categoryConfiguration?authoringCategories(categoryConfiguration):[],[categoryConfiguration]);
  const selectedCategoryIds=useMemo(()=>new Set(categoryConfiguration?.configuration.categoryIds??[]),[categoryConfiguration]);
  const productCategories=useMemo(()=>categoryNodes.filter(node=>!node.parentId&&(node.custom||categoryNodes.some(child=>selectedCategoryIds.has(child.id)&&categoryAncestry(categoryNodes,child.id).some(parent=>parent.id===node.id)))),[categoryNodes,selectedCategoryIds]);
  const selectedTaxonomy=useMemo(()=>categoryConfiguration?resolveAuthoringCategory(categoryConfiguration,data.category,data.subcategory,data.selectedCategoryId):undefined,[categoryConfiguration,data.category,data.subcategory,data.selectedCategoryId]);
  const rootCategory=selectedTaxonomy?categoryAncestry(categoryNodes,selectedTaxonomy.id).at(-1):undefined;
  const categoryNoLongerEnabled=Boolean(data.category&&categoryConfiguration&&(!selectedTaxonomy||!selectedTaxonomy.custom&&!selectedCategoryIds.has(selectedTaxonomy.id)));
  const storeId=store?.id??"";
  const configuredAttributeDefinitions=useMemo(()=>categoryConfiguration&&selectedTaxonomy?authoringAttributes(categoryConfiguration,selectedTaxonomy.id):[],[categoryConfiguration,selectedTaxonomy]);
  const requiredFields = useMemo(
    () => configuredAttributeDefinitions.filter((item) => item.isRequired).map((item) => item.label),
    [configuredAttributeDefinitions],
  );
  const configuredSubcategories=useMemo(()=>rootCategory?categoryNodes.filter(node=>node.id!==rootCategory.id&&(node.custom||selectedCategoryIds.has(node.id))&&categoryAncestry(categoryNodes,node.id).some(parent=>parent.id===rootCategory.id)):[],[categoryNodes,rootCategory,selectedCategoryIds]);
  useEffect(() => {
    const warn = (event: BeforeUnloadEvent) => {
      if (dirty) event.preventDefault();
    };
    window.addEventListener("beforeunload", warn);
    return () => window.removeEventListener("beforeunload", warn);
  }, [dirty]);
  const completeness = useMemo(() => {
    const checks = [
      data.title.trim(),
      data.category,
      data.description.trim(),
      Number(data.price) > 0,
      data.quantity !== "",
      data.images.length > 0,
      data.category
        ? requiredFields.every((label) => data.attributes[label]?.trim())
        : false,
    ];
    return Math.round((checks.filter(Boolean).length / checks.length) * 100);
  }, [data, requiredFields]);

  function update<K extends keyof ListingFormData>(
    key: K,
    value: ListingFormData[K],
  ) {
    setData((current) => ({ ...current, [key]: value }));
    setErrors((current) => {
      const next = { ...current };
      delete next[String(key)];
      return next;
    });
  }
  async function changeCategory(id:string){
    const next=categoryNodes.find(node=>node.id===id);
    if(Object.values(data.attributes).some(Boolean)&&!await confirmAction("Discard category-specific values before choosing another category?"))return;
    setData(current=>({...current,category:next?.name??"",selectedCategoryId:next?.id,subcategory:"",attributes:{},typedAttributes:{},persistedAttributeValues:{}}));setErrors({});
  }
  function changeSubcategory(id:string){
    const next=categoryNodes.find(node=>node.id===(id||rootCategory?.id));if(!next||!categoryConfiguration)return;
    const future=authoringAttributes(categoryConfiguration,next.id),retained=new Set(future.filter(field=>configuredAttributeDefinitions.some(old=>old.id===field.id)).map(field=>field.label));
    const keep=<T,>(values:Record<string,T>|undefined)=>Object.fromEntries(Object.entries(values??{}).filter(([key])=>retained.has(key)));
    setData(current=>({...current,selectedCategoryId:next.id,subcategory:next.id===rootCategory?.id?"":next.name,attributes:keep(current.attributes),typedAttributes:keep(current.typedAttributes),persistedAttributeValues:keep(current.persistedAttributeValues)}));setErrors({});
  }
  function addTags(values: string[]) {
    const candidates = values.map((tag) => tag.trim()).filter(Boolean);
    if (!candidates.length) return;
    const invalid = candidates.find(
      (tag) =>
        !/^[A-Za-z0-9][A-Za-z0-9 _-]{0,19}$/.test(tag) ||
        /^\d+\.\d+$/.test(tag),
    );
    if (invalid) {
      setErrors((current) => ({ ...current, tags: `“${invalid}” is not a valid keyword.` }));
      return;
    }
    const next = [...data.tags];
    candidates.forEach((tag) => {
      if (!next.some((item) => item.toLowerCase() === tag.toLowerCase())) next.push(tag);
    });
    if (next.length > 20) {
      setErrors((current) => ({ ...current, tags: "Use no more than 20 keywords." }));
      return;
    }
    update("tags", next);
  }
  function changeTagInput(value: string) {
    if (!value.includes(",")) {
      setTagInput(value);
      return;
    }
    const parts = value.split(",");
    addTags(parts.slice(0, -1));
    setTagInput(parts.at(-1) ?? "");
  }
  function commitTagInput() {
    if (!tagInput.trim()) return;
    addTags([tagInput]);
    setTagInput("");
  }
  function removeTag(tag: string) {
    update("tags", data.tags.filter((item) => item !== tag));
  }
  async function chooseImages(event: ChangeEvent<HTMLInputElement>) {
    const files = Array.from(event.target.files ?? []);
    setImageError("");
    if (data.images.length + files.length > 20) {
      setImageError("A listing can contain up to 20 photos.");
      event.target.value = "";
      return;
    }
    const invalid = files.find(
      (file) => !imageTypes.includes(file.type) || file.size > maxImageBytes,
    );
    if (invalid) {
      setImageError(
        `${invalid.name} must be JPEG, PNG, or WebP and no larger than 5 MB.`,
      );
      event.target.value = "";
      return;
    }
    const next: ListingImage[] = await Promise.all(files.map(async(file) => ({
      id: `${file.name}-${file.lastModified}-${crypto.randomUUID()}`,
      src: await readDataUrl(file),
      name: file.name,
      local: true,
    })));
    update("images", [...data.images, ...next]);
    event.target.value = "";
  }
  function removeImage(image: ListingImage) {
    if (image.local) URL.revokeObjectURL(image.src);
    update(
      "images",
      data.images.filter((item) => item.id !== image.id),
    );
  }
  function makePrimary(index: number) {
    const next = [...data.images];
    const [image] = next.splice(index, 1);
    next.unshift(image);
    update("images", next);
  }
  function reorderImage(sourceId: string, targetId: string) {
    if (sourceId === targetId) return;
    const next = [...data.images];
    const source = next.findIndex((image) => image.id === sourceId);
    const target = next.findIndex((image) => image.id === targetId);
    if (source < 0 || target < 0) return;
    const [image] = next.splice(source, 1);
    next.splice(target, 0, image);
    update("images", next);
  }
  function startImageDrag(event: DragEvent<HTMLElement>, imageId: string) {
    setDraggedImageId(imageId);
    event.dataTransfer.effectAllowed = "move";
    event.dataTransfer.setData("text/plain", imageId);
  }
  function dropImage(event: DragEvent<HTMLElement>, targetId: string) {
    event.preventDefault();
    const sourceId = event.dataTransfer.getData("text/plain") || draggedImageId;
    if (sourceId) reorderImage(sourceId, targetId);
    setDraggedImageId(null);
    setDragTargetId(null);
  }
  function moveImageWithKeyboard(imageId: string, direction: -1 | 1) {
    const index = data.images.findIndex((image) => image.id === imageId);
    const target = index + direction;
    if (index < 0 || target < 0 || target >= data.images.length) return;
    reorderImage(imageId, data.images[target].id);
  }
  function addVariant() {
    update("variants", [
      ...data.variants,
      {
        id: crypto.randomUUID(),
        label: "",
        price: Number(data.price) || 0,
        stock: Number(data.quantity) || 0,
      },
    ]);
  }
  function updateVariant(
    index: number,
    field: "label" | "price" | "stock",
    value: string,
  ) {
    update(
      "variants",
      data.variants.map((item, itemIndex) =>
        itemIndex === index
          ? { ...item, [field]: field === "label" ? value : Number(value) }
          : item,
      ),
    );
  }
  function removeVariant(index: number) {
    update(
      "variants",
      data.variants.filter((_, itemIndex) => itemIndex !== index),
    );
  }
  const saveHooks = {
    onPersisted: (product: {id:string;version:number}) => {
      setData((current) => ({...current,id:product.id,version:product.version}));
      void (async () => { const user = (await getAuthClient().auth.getUser()).data.user; if(user)sessionStorage.removeItem(`conflumix:trove:pending:${user.id}`); })();
      if (mode === "create") window.history.replaceState(window.history.state,"",`/new-products/sell/${product.id}/edit`);
    },
    onImagePath: (imageId:string,objectPath:string|undefined) => setData((current) => ({...current,images:current.images.map((image) => image.id===imageId?{...image,objectPath}:image)})),
    onMediaPersisted: (imageId:string,media:{id:string;objectPath:string}) => setData((current) => ({...current,images:current.images.map((image) => image.id===imageId?{...image,id:media.id,objectPath:media.objectPath,local:false}:image)})),
  };
  async function rememberCreate(id:string) {
    if (data.version) return;
    const user = (await getAuthClient().auth.getUser()).data.user;
    if (user) sessionStorage.setItem(`conflumix:trove:pending:${user.id}`,id);
  }
  async function saveDraft() {
    if (savingRef.current) return;
    savingRef.current = true; setSaving(true);
    const clientId = data.id ?? crypto.randomUUID();
    if (!data.id) setData((current) => ({ ...current, id: clientId }));
    const draft = {
      ...data,
      storeId,
      id: clientId,
      status: "draft" as const,
      images: data.images,
    };
    try {
      await rememberCreate(clientId);
      const persisted = await productToListing(await saveProduct(draft, saveHooks));
      data.images.filter((image) => image.local).forEach((image) => URL.revokeObjectURL(image.src));
      setData(persisted);
      setInitial(JSON.stringify(persisted));
      setNotice(
        "Draft saved successfully.",
      );
      router.replace(`/new-products/sell/${persisted.id}/edit`);
    } catch (error) {
      setNotice(error instanceof Error ? error.message : "The draft could not be saved. Please try again.");
    } finally { savingRef.current = false; setSaving(false); }
  }
  async function publish(event: FormEvent) {
    event.preventDefault();
    if (savingRef.current) return;
    const nextErrors = validateListing(data);
    if (categoryNoLongerEnabled) nextErrors.category = "This listing's category is no longer enabled. Enable it in Seller Center or choose another configured category.";
    requiredFields.forEach((label) => {
      if (!data.attributes[label]?.trim())
        nextErrors[`attribute-${label}`] = `Enter ${label.toLowerCase()}.`;
    });
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length) {
      window.setTimeout(() => summaryRef.current?.focus(), 0);
      return;
    }
    savingRef.current = true; setSaving(true);
    const clientId = data.id ?? crypto.randomUUID();
    if (!data.id) setData((current) => ({ ...current, id: clientId }));
    const saved = {
      ...data,
      storeId,
      id: clientId,
      status: "draft" as const,
      images: data.images,
    };
    try {
      await rememberCreate(clientId);
      const persisted = await productToListing(await saveProduct(saved, saveHooks));
      setData(persisted); setInitial(JSON.stringify(persisted));
      setNotice(persisted.status === "published" ? "Product changes saved." : "Listing saved. Review the backend quality check before publishing.");
      router.push(persisted.status === "published" ? `/new-products/${persisted.id}` : `/new-products/sell/${persisted.id}/quality`);
    } catch (error) {
      setNotice(error instanceof Error ? error.message : "The listing could not be saved. Please try again.");
    } finally { savingRef.current = false; setSaving(false); }
  }
  async function cancel() {
    if (
      !dirty ||
      await confirmAction(
        "Discard unsaved changes? Saved drafts will remain available.",
      )
    )
      router.push("/new-products");
  }

  if (!ready) return <div className="route-loading">Loading listing form…</div>;
  if (missing) return <ListingNotFound />;
  if (!categoryConfiguration || !store || !categoryConfiguration.configuration.completedAt || productCategories.length === 0)
    return (
      <PublicShell>
        <div className="product-not-found">
          <p className="section-kicker">Seller setup required</p>
          <h1>{setupError ? "Seller information unavailable." : "Configure your product categories."}</h1>
          <p>{setupError || "Complete and save your TROVE category configuration before creating a listing."}</p>
          <div className="seller-required-actions">
            <Link
              className="button button--primary"
              href="/dashboard/seller-center/new-products/categories"
            >
              Configure categories
            </Link>
          </div>
        </div>
      </PublicShell>
    );
  return (
    <PublicShell>
      <div className="seller-page">
        <div className="page-container">
          <nav className="product-breadcrumb" aria-label="Breadcrumb">
            <Link href="/">Home</Link>
            <Icon name="chevron" size={14} />
            <Link href="/new-products">New Products</Link>
            <Icon name="chevron" size={14} />
            <span>Sell</span>
            <Icon name="chevron" size={14} />
            <span aria-current="page">
              {mode === "create" ? "Create Listing" : "Edit Listing"}
            </span>
          </nav>
          <header className="seller-heading">
            <div>
              <p className="section-kicker">
                Seller workflow
              </p>
              <h1>
                {mode === "create"
                  ? "Create a New Product Listing"
                  : `Edit ${product?.title}`}
              </h1>
              <p>
                Build a clear, useful product listing for your customers.
              </p>
            </div>
            <button
              className="button button--secondary"
              type="button"
              onClick={cancel}
            >
              Cancel
            </button>
          </header>
          {mode === "create" && recoverableDraft && <p role="status">A saved draft from an interrupted attempt is available. <Link href={`/new-products/sell/${recoverableDraft}/edit`}>Resume that draft</Link>, or continue creating a separate product.</p>}
          <div className="seller-layout">
            <form className="listing-form" noValidate onSubmit={publish}>
              {categoryNoLongerEnabled && <div className="configuration-hint" role="status">This listing keeps its existing category and attributes, but changes cannot be saved until the category is enabled again or replaced.</div>}
              {Object.keys(errors).length > 0 && (
                <div
                  className="listing-error-summary"
                  ref={summaryRef}
                  tabIndex={-1}
                  role="alert"
                >
                  <h2>
                    Review {Object.keys(errors).length} issue
                    {Object.keys(errors).length === 1 ? "" : "s"} before
                    publishing
                  </h2>
                  <ul>
                    {Object.entries(errors)
                      .slice(0, 8)
                      .map(([key, message]) => (
                        <li key={key}>
                          <a href={`#${key}`}>{message}</a>
                        </li>
                      ))}
                  </ul>
                </div>
              )}
              <FormSection
                number="01"
                title="Basic information"
                description="Give buyers the essential product details."
              >
                <Field label="Product title" id="title" error={errors.title}>
                  <input
                    id="title"
                    value={data.title}
                    maxLength={100}
                    onChange={(event) => update("title", event.target.value)}
                    aria-invalid={Boolean(errors.title)}
                    aria-describedby={
                      errors.title ? "title-error" : "title-help"
                    }
                  />
                  <small id="title-help">
                    Use the product name buyers would search for.{" "}
                    {data.title.length}/100
                  </small>
                </Field>
                <Field label="Category" id="category" error={errors.category}>
                  <ThemeSelect
                    id="category"
                    value={rootCategory?.id??""}
                    onChange={(event) =>
                      changeCategory(
                        event.target.value as ListingFormData["category"],
                      )
                    }
                    aria-invalid={Boolean(errors.category)}
                  >
                    <option value="">Choose a category</option>
                    {productCategories.map((category) => (
                      <option key={category.id} value={category.id}>{category.name}</option>
                    ))}
                  </ThemeSelect>
                </Field>
                {data.category && configuredSubcategories.length > 0 && (
                  <Field label="Subcategory" id="subcategory">
                    <ThemeSelect
                      id="subcategory"
                      value={data.subcategory?selectedTaxonomy?.id??"":""}
                      onChange={(event) =>
                        changeSubcategory(event.target.value)
                      }
                    >
                      <option value="">No subcategory</option>
                      {configuredSubcategories.map((subcategory) => (
                        <option key={subcategory.id} value={subcategory.id}>{subcategory.name}</option>
                      ))}
                    </ThemeSelect>
                  </Field>
                )}
                <Field
                  label="Description"
                  id="description"
                  error={errors.description}
                  wide
                >
                  <textarea
                    id="description"
                    rows={6}
                    value={data.description}
                    onChange={(event) =>
                      update("description", event.target.value)
                    }
                    aria-invalid={Boolean(errors.description)}
                    placeholder="Describe features, included items, compatibility, dimensions, and important limitations."
                  />
                </Field>
                <Field
                  label="Search keywords"
                  id="tags"
                  error={errors.tags}
                  wide
                >
                  {data.tags.length > 0 && (
                    <div className="listing-tag-list" aria-label="Selected search keywords">
                      {data.tags.map((tag) => (
                        <span key={tag}>
                          {tag}
                          <button type="button" aria-label={`Remove ${tag}`} onClick={() => removeTag(tag)}>×</button>
                        </span>
                      ))}
                    </div>
                  )}
                  <input
                    id="tags"
                    value={tagInput}
                    onChange={(event) => changeTagInput(event.target.value)}
                    onBlur={commitTagInput}
                    onKeyDown={(event) => {
                      if (event.key === "Enter") {
                        event.preventDefault();
                        commitTagInput();
                      }
                    }}
                    aria-invalid={Boolean(errors.tags)}
                    placeholder={data.tags.length ? "Add another keyword" : "wireless, headphones, bluetooth"}
                  />
                  <small>
                    {data.tags.length}/20 keywords selected. Type a comma or press Enter to add one.
                    Each keyword must be 1–20 characters and start with a letter or number.
                  </small>
                </Field>
                <Field label="SKU" id="sku">
                  <input
                    id="sku"
                    value={data.sku}
                    maxLength={64}
                    onChange={(event) => update("sku", event.target.value)}
                    placeholder="e.g. HDP-BLK-001"
                  />
                  <small>Your internal stock-keeping code. Customers will not use this to search.</small>
                </Field>
                <ShopSectionSelector storeId={storeId} value={data.sectionId} onChange={(sectionId) => update("sectionId", sectionId)} />
              </FormSection>
              <FormSection
                number="02"
                title="Product images"
                description="Add up to 20 JPEG, PNG, or WebP files, each no larger than 5 MB."
              >
                <div className="image-manager">
                  <input
                    ref={fileRef}
                    className="sr-only"
                    id="images"
                    type="file"
                    accept="image/jpeg,image/png,image/webp"
                    multiple
                    onChange={chooseImages}
                  />
                  <button
                    className="image-picker"
                    type="button"
                    onClick={() => fileRef.current?.click()}
                  >
                    <Icon name="plus" />
                    <strong>Select product images</strong>
                    <span>
                      Drag photos to reorder them. The first photo is the
                      customer-facing cover. Images upload securely when saved.
                    </span>
                  </button>
                  {(imageError || errors.images) && (
                    <p id="images-error" className="field-error" role="alert">
                      {imageError || errors.images}
                    </p>
                  )}
                  {data.images.length > 0 && (
                    <div className="image-preview-grid" role="list" aria-label="Product image order">
                      {data.images.map((image, index) => (
                        <figure
                          key={image.id}
                          role="listitem"
                          tabIndex={0}
                          draggable
                          className={`${draggedImageId === image.id ? "is-dragging" : ""} ${dragTargetId === image.id ? "is-drag-target" : ""}`.trim()}
                          aria-label={`${image.name}, position ${index + 1}${index === 0 ? ", cover image" : ""}. Drag to reorder. Use Alt and arrow keys to move.`}
                          onDragStart={(event) => startImageDrag(event, image.id)}
                          onDragOver={(event) => {
                            event.preventDefault();
                            event.dataTransfer.dropEffect = "move";
                            setDragTargetId(image.id);
                          }}
                          onDragLeave={() => setDragTargetId((current) => current === image.id ? null : current)}
                          onDrop={(event) => dropImage(event, image.id)}
                          onDragEnd={() => { setDraggedImageId(null); setDragTargetId(null); }}
                          onKeyDown={(event) => {
                            if (!event.altKey || (event.key !== "ArrowLeft" && event.key !== "ArrowRight")) return;
                            event.preventDefault();
                            moveImageWithKeyboard(image.id, event.key === "ArrowLeft" ? -1 : 1);
                          }}
                        >
                          <div className="image-preview-media">
                            <Image
                              src={image.src}
                              alt={`${data.title || "Product"} preview ${index + 1}`}
                              fill
                              // Supabase signed URLs are private, expiring URLs. Bypass
                              // Next's remote image optimizer so they do not require a
                              // public hostname allow-list and are fetched directly by
                              // the browser with their signed query token.
                              unoptimized
                              sizes="140px"
                            />
                            <span className="image-drag-handle" aria-hidden="true">
                              <svg viewBox="0 0 20 20" width="18" height="18"><circle cx="6" cy="5" r="1.5"/><circle cx="14" cy="5" r="1.5"/><circle cx="6" cy="10" r="1.5"/><circle cx="14" cy="10" r="1.5"/><circle cx="6" cy="15" r="1.5"/><circle cx="14" cy="15" r="1.5"/></svg>
                            </span>
                            <button
                              className="image-remove-button"
                              type="button"
                              aria-label={`Remove ${image.name}`}
                              title="Remove image"
                              onClick={() => removeImage(image)}
                            >
                              <svg aria-hidden="true" viewBox="0 0 24 24" width="17" height="17"><path d="M4 7h16M9 7V4h6v3m3 0-1 13H7L6 7m4 4v5m4-5v5" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round"/></svg>
                            </button>
                          </div>
                          <figcaption>
                            <strong className={index === 0 ? "image-cover-label" : "image-position-label"}>
                              {index === 0 ? "Cover image" : `Position ${index + 1}`}
                            </strong>
                            {index > 0 && (
                              <button
                                type="button"
                                onClick={() => makePrimary(index)}
                              >
                                Set as cover
                              </button>
                            )}
                          </figcaption>
                        </figure>
                      ))}
                    </div>
                  )}
                </div>
              </FormSection>
              <FormSection
                number="03"
                title="Pricing and availability"
                description="Stock status is derived from the available quantity."
              >
                <Field label="Price (PKR)" id="price" error={errors.price}>
                  <input
                    id="price"
                    inputMode="decimal"
                    value={data.price}
                    onChange={(event) => update("price", event.target.value)}
                    placeholder="28500"
                    aria-invalid={Boolean(errors.price)}
                  />
                </Field>
                <Field
                  label="Available quantity"
                  id="quantity"
                  error={errors.quantity}
                >
                  <input
                    id="quantity"
                    inputMode="numeric"
                    value={data.quantity}
                    onChange={(event) => update("quantity", event.target.value)}
                    placeholder="0"
                    aria-invalid={Boolean(errors.quantity)}
                  />
                  <small>
                    {Number(data.quantity) > 0
                      ? "Listing will appear in stock."
                      : "Zero quantity appears out of stock."}
                  </small>
                </Field>
              </FormSection>
              <FormSection
                number="04"
                title="Variations"
                description="Optional: add purchasable options with their own price and quantity."
              >
                <div className="variant-editor">
                  {data.variants.map((variant, index) => (
                    <div key={variant.id} id={`variant-${index}`}>
                      <label>
                        Option name
                        <input
                          value={variant.label}
                          onChange={(event) =>
                            updateVariant(index, "label", event.target.value)
                          }
                          placeholder="Black, 512GB, Large…"
                        />
                      </label>
                      <label>
                        Price
                        <input
                          inputMode="decimal"
                          value={variant.price || ""}
                          onChange={(event) =>
                            updateVariant(index, "price", event.target.value)
                          }
                        />
                      </label>
                      <label>
                        Quantity
                        <input
                          inputMode="numeric"
                          value={variant.stock}
                          onChange={(event) =>
                            updateVariant(index, "stock", event.target.value)
                          }
                        />
                      </label>
                      <button
                        type="button"
                        onClick={() => removeVariant(index)}
                      >
                        Remove
                      </button>
                      {errors[`variant-${index}`] && (
                        <p className="field-error">
                          {errors[`variant-${index}`]}
                        </p>
                      )}
                    </div>
                  ))}
                  <button
                    className="button button--secondary"
                    type="button"
                    onClick={addVariant}
                  >
                    Add variation
                  </button>
                </div>
              </FormSection>
              <FormSection
                number="05"
                title="Product specifications"
                description="These fields also power the product-detail requirement checker."
              >
                {data.category ? (
                  <div className="listing-fields">
                    {configuredAttributeDefinitions.map(definition=>{
                      const spec=attributeSpec(definition),label=definition.label;
                      const hasChange=Object.hasOwn(data.typedAttributes??{},label);
                      const value=hasChange?data.typedAttributes![label]:attributeInputValue(spec,data.persistedAttributeValues?.[label]??data.attributes[label]);
                      return <DynamicAttributeField key={definition.id} definition={spec} value={value} legacy={value===null?data.attributes[label]:undefined} error={errors[`attribute-${label}`]} onChange={next=>setData(old=>({...old,typedAttributes:{...old.typedAttributes,[label]:next},attributes:{...old.attributes,[label]:attributeCaption(next)}}))}/>;
                    })}
                  </div>
                ) : (
                  <p className="listing-empty">
                    Choose a category to see its relevant specifications.
                  </p>
                )}
                <ListingSpecificationsEditor values={data.listingSpecs??[]} onChange={values=>update("listingSpecs",values)}/>
              </FormSection>
              <FormSection
                number="06"
                title="Delivery and policies"
                description="Optional seller-supplied terms. Do not promise what you cannot provide."
              >
                <div className="form-field"><span>Product location</span><LocationSelector value={data.locationId} onApply={location=>setData(old=>({...old,locationId:location?.id??null,clearLocation:!location}))}/><small>Select the actual product location. Your discovery scope does not set it.</small></div>
                <Field label="Delivery information" id="delivery" wide>
                  <textarea
                    id="delivery"
                    rows={3}
                    value={data.delivery}
                    onChange={(event) => update("delivery", event.target.value)}
                  />
                </Field>
                <Field label="Cancellation terms" id="cancellation">
                  <textarea
                    id="cancellation"
                    rows={3}
                    value={data.cancellation}
                    onChange={(event) =>
                      update("cancellation", event.target.value)
                    }
                  />
                </Field>
                <Field label="Return terms" id="returns">
                  <textarea
                    id="returns"
                    rows={3}
                    value={data.returns}
                    onChange={(event) => update("returns", event.target.value)}
                  />
                </Field>
              </FormSection>
              <div className="listing-actions">
                {mode === "edit" && identifier && (
                  <Link
                    className="button button--secondary"
                    href={`/new-products/sell/${encodeURIComponent(identifier)}/quality`}
                  >
                    Quality check
                  </Link>
                )}
                <button
                  className="button button--secondary"
                  type="button"
                  onClick={saveDraft}
                  disabled={saving}
                >
                  {saving ? "Saving…" : "Save draft"}
                </button>
                <button
                  className="button button--secondary"
                  type="button"
                  onClick={() => setPreviewOpen(true)}
                  disabled={saving}
                >
                  Preview listing
                </button>
                <button className="button button--primary" type="submit" disabled={saving}>
                  {saving ? "Saving…" : mode === "create" ? "Publish listing" : "Save changes"}
                </button>
              </div>
            </form>
            <aside className="listing-sidebar">
              <div className="completeness">
                <span>Listing completeness</span>
                <strong>{completeness}%</strong>
                <div>
                  <i style={{ width: `${completeness}%` }} />
                </div>
                <p>
                  Publication still checks every required field. This indicator
                  is guidance, not approval.
                </p>
              </div>
              <ListingPreview data={data} />
              <div className="current-seller">
                <span>Seller</span>
                <strong>{store.name || currentSeller.name}</strong>
                <p>{currentSeller.locality}</p>
              </div>
            </aside>
          </div>
        </div>
      </div>
      {previewOpen && (
        <PreviewDialog data={data} onClose={() => setPreviewOpen(false)} />
      )}{" "}
      {notice && (
        <div className="product-toast" role="status">
          {notice}
        </div>
      )}
    </PublicShell>
  );
}

function readDataUrl(file:File){return new Promise<string>((resolve,reject)=>{const reader=new FileReader();reader.onload=()=>resolve(String(reader.result));reader.onerror=()=>reject(reader.error);reader.readAsDataURL(file)})}

function FormSection({
  number,
  title,
  description,
  children,
}: {
  number: string;
  title: string;
  description: string;
  children: React.ReactNode;
}) {
  return (
    <section className="listing-section">
      <header>
        <span>{number}</span>
        <div>
          <h2>{title}</h2>
          <p>{description}</p>
        </div>
      </header>
      <div className="listing-fields">{children}</div>
    </section>
  );
}
function Field({
  label,
  id,
  error,
  wide,
  children,
}: {
  label: string;
  id: string;
  error?: string;
  wide?: boolean;
  children: React.ReactNode;
}) {
  return (
    <label className={`listing-field ${wide ? "is-wide" : ""}`} htmlFor={id}>
      {label}
      {children}
      {error && (
        <span className="field-error" id={`${id}-error`}>
          {error}
        </span>
      )}
    </label>
  );
}
function ListingPreview({ data }: { data: ListingFormData }) {
  return (
    <article className="listing-preview">
      <div className="listing-preview__image">
        {data.images[0] ? (
          <Image
            src={data.images[0].src}
            alt="Current listing preview"
            fill
            unoptimized={data.images[0].local}
            sizes="280px"
          />
        ) : (
          <span>Image preview</span>
        )}
      </div>
      <div>
        <span>{data.category || "Category"}</span>
        <h2>{data.title || "Your product title"}</h2>
        <strong>
          {Number(data.price) > 0
            ? money.format(Number(data.price))
            : "Price not set"}
        </strong>
        <p>{currentSeller.name}</p>
        <small>
          {Number(data.quantity) > 0
            ? `${data.quantity} in stock`
            : "Out of stock"}
        </small>
      </div>
    </article>
  );
}
function PreviewDialog({
  data,
  onClose,
}: {
  data: ListingFormData;
  onClose: () => void;
}) {
  const closeRef = useRef<HTMLButtonElement>(null);
  useEffect(() => {
    closeRef.current?.focus();
    const escape = (event: KeyboardEvent) =>
      event.key === "Escape" && onClose();
    window.addEventListener("keydown", escape);
    return () => window.removeEventListener("keydown", escape);
  }, [onClose]);
  return (
    <div
      className="listing-preview-backdrop"
      role="dialog"
      aria-modal="true"
      aria-labelledby="preview-title"
      onMouseDown={(event) => event.target === event.currentTarget && onClose()}
    >
      <section>
        <button
          ref={closeRef}
          type="button"
          onClick={onClose}
          aria-label="Close listing preview"
        >
          <Icon name="close" />
        </button>
        <p className="section-kicker">Buyer view</p>
        <h2 id="preview-title">{data.title || "Untitled product"}</h2>
        <ListingPreview data={data} />
        <p>{data.description || "No description entered yet."}</p>
        {data.category && (
          <dl className="specification-list">
            {Object.keys(data.attributes).map((label) => (
              <div key={label}>
                <dt>{label}</dt>
                <dd>{data.attributes[label] || "Not provided"}</dd>
              </div>
            ))}
          </dl>
        )}
      </section>
    </div>
  );
}

export function ListingNotFound() {
  return (
    <PublicShell>
      <div className="product-not-found">
        <p className="section-kicker">Listing unavailable</p>
        <h1>We could not find that listing.</h1>
        <p>
          Use a valid product ID or slug to open the listing editor.
        </p>
        <Link className="button button--primary" href="/new-products/browse">
          Browse New Products
        </Link>
      </div>
    </PublicShell>
  );
}

export function findLocalOrFixture(identifier: string) {
  const fixture = products.find(
    (item) => item.id === identifier || item.slug === identifier,
  );
  return fixture;
}
