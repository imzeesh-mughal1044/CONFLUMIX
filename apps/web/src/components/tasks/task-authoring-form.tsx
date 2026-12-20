"use client";
import {DynamicAttributeField,type TypedValue} from "@/components/system/dynamic-attribute-fields";
import {attributeSpec,attributeInputValue,attributeCaption,attributePayload} from "@/services/attribute-contract";
import type {CategoryAttribute} from "@/types/category-configuration";
import {LocationSelector} from "@/components/system/location-selector";
import {confirmAction} from "@/components/system/feedback-provider";
import {ThemeSelect} from "@/components/system/theme-select";
import Link from "next/link";
import {getForgeProfile,forgeRoleComplete} from "@/services/forge-profile-api";
import {
  useEffect,
  useMemo,
  useRef,
  useState,
  type FormEvent,
  type ReactNode,
} from "react";
import { useRouter } from "next/navigation";
import { PublicShell } from "@/components/public/public-shell";
import { TaskCard } from "./task-card";
import { TaskSkillEntry } from "./task-skill-entry";
import { forgeSkillSuggestions, partitionForgeSkills } from "@/lib/forge-skills";
import { TaskCategoryPicker } from "./task-category-picker";
import { forgeCategoryParentId } from "@/lib/forge-category-search";
import {
  customTaskCategory,
  taskAuthoringCategories,
} from "@/data/task-authoring";
import {
  closeAuthoredTask,
  findAuthoredTask,
  readAuthoredTasks,
  saveAuthoredTask,
  slugifyTask,
} from "@/services/task-authoring";
import { readAuthSession, type AuthSession } from "@/lib/auth";
import { listTaskAttachments, uploadTaskAttachment, removeTaskAttachment, downloadTaskAttachment, type TaskAttachment } from "@/services/task-api";
import { createForgeTask, getForgeTaskSkillSupport, getForgeSkills, getForgeTaskCategories, getForgeTaskForEdit, TaskApiError, updateForgeTask, type PersistedForgeTask, type ForgeReferenceOption } from "@/services/task-api";
import type {
  AuthoredTask,
  TaskAuthoringCategory,
  TaskBudgetType,
  TaskDetail,
  TaskDuration,
  TaskExperience,
} from "@/types/tasks";

type FormState = {
  typedCategoryFields?:Record<string,TypedValue>;
  locationId?:string|null;
  clearLocation?:boolean;
  title: string;
  description: string;
  categoryId: string;
  categoryGroupId: string;
  customCategoryName: string;
  skills: string[];
  expectedDeliverable: string;
  capability: string;
  experience: TaskExperience;
  submissionExpectation: string;
  deadline: string;
  duration: TaskDuration;
  budgetType: TaskBudgetType;
  budget: string;
  compensationConditions: string;
  categoryFields: Record<string, string>;
};
const empty: FormState = {
  title: "",
  description: "",
  categoryId: "",
  categoryGroupId: "",
  customCategoryName: "",
  skills: [],
  expectedDeliverable: "",
  capability: "",
  experience: "Intermediate",
  submissionExpectation: "",
  deadline: "",
  duration: "1–3 days",
  budgetType: "Fixed price",
  budget: "",
  compensationConditions: "",
  categoryFields: {},typedCategoryFields:{},
};
const currentDay=new Date();
const today=`${currentDay.getFullYear()}-${String(currentDay.getMonth()+1).padStart(2,"0")}-${String(currentDay.getDate()).padStart(2,"0")}`;
function broadCategory(category?: TaskAuthoringCategory) {
  if (!category) return "Other";
  if (category.group === "Design & Multimedia") return "Design";
  if (category.group === "Writing, Language & Documents")
    return category.id === "research" ? "Research" : "Writing";
  if (category.group === "Data & Analytics") return "Data Analysis";
  if (category.group === "Administrative & Educational Tasks")
    return "Office and Digital Support";
  if (category.group === "Marketing & Online Business")
    return "Office and Digital Support";
  return "Programming";
}
function initialFromTask(task: TaskDetail): FormState {
  const match =
    taskAuthoringCategories.find(
      (category) => category.label === task.category,
    ) ||
    taskAuthoringCategories.find(
      (category) =>
        category.group === "Data & Analytics" &&
        task.category === "Data Analysis",
    ) ||
    taskAuthoringCategories.find(
      (category) =>
        category.group === "Software & Development" &&
        task.category === "Programming",
    ) ||
    taskAuthoringCategories.find(
      (category) =>
        category.group === "Design & Multimedia" && task.category === "Design",
    ) ||
    taskAuthoringCategories.find(
      (category) => category.id === "research" && task.category === "Research",
    ) ||
    taskAuthoringCategories.find(
      (category) =>
        category.group === "Writing, Language & Documents" &&
        task.category === "Writing",
    ) ||
    taskAuthoringCategories.find(
      (category) =>
        category.group === "Administrative & Educational Tasks" &&
        task.category === "Office and Digital Support",
    );
  const authored = findAuthoredTask(task.id);
  if (authored)
    return {
      title: authored.title,
      description: authored.description,
      categoryId: authored.authoringCategory,
      categoryGroupId: "",
      customCategoryName: authored.customCategoryName ?? "",
      skills: authored.skills,
      expectedDeliverable: authored.expectedDeliverable,
      capability: authored.capability,
      experience: authored.experience,
      submissionExpectation: authored.submissionExpectation,
      deadline: authored.deadline,
      duration: authored.duration,
      budgetType: authored.budgetType,
      budget: String(authored.budget),
      compensationConditions: authored.compensationConditions,
      categoryFields: authored.categoryFields,
    };
  return {
    ...empty,
    title: task.title,
    description: task.description,
    categoryId: match?.id ?? "custom",
    customCategoryName: match ? "" : task.category,
    skills: task.skills,
    expectedDeliverable: task.expectedDeliverable,
    capability: task.requirements.join("\n"),
    submissionExpectation: task.submissionExpectation,
    deadline: task.deadline,
    budget: String(task.budget),
  };
}
function initialFromPersisted(task: PersistedForgeTask): FormState {
  return {
    ...empty,locationId:task.locationId, title: task.title, description: task.description, categoryId: task.categorySlug,
    customCategoryName: "", skills: [...task.skills.map((skill) => skill.name), ...(task.customSkills ?? [])],
    expectedDeliverable: task.expectedDeliverable, capability: task.requirements.join("\n"),
    experience: task.experienceLevel === "beginner" ? "Beginner" : task.experienceLevel === "expert" ? "Expert" : "Intermediate",
    submissionExpectation: task.submissionExpectation, deadline: task.deadline.slice(0, 10), duration: task.duration as TaskDuration,
    budgetType: task.budgetType === "hourly" ? "Hourly" : "Fixed price", budget: String(task.budgetAmount ?? ""),
    categoryFields: Object.fromEntries(Object.entries(task.categoryFields??{}).map(([key,value])=>[key,attributeCaption(value)])), compensationConditions: task.compensationConditions ?? "",
  };
}
function taskDetailFromPersisted(task: PersistedForgeTask, owner: string): TaskDetail {
  return {
    id: task.id, slug: task.slug, title: task.title, description: task.description,
    category: task.categoryName, skills: [...task.skills.map((skill) => skill.name), ...(task.customSkills ?? [])], budget: task.budgetAmount ?? 0,
    deadline: task.deadline.slice(0, 10), status: ["draft", "published", "receiving_proposals"].includes(task.status) ? "open" : "closed",
    owner, arrangement: "Remote", locality: "Lahore", createdAt: task.createdAt,
    expectedDeliverable: task.expectedDeliverable, requirements: task.requirements,
    submissionExpectation: task.submissionExpectation,
  };
}
export function TaskAuthoringForm({
  mode,
  identifier,
}: {
  mode: "create" | "edit";
  identifier?: string;
}) {
  const router = useRouter(),
    summaryRef = useRef<HTMLDivElement>(null),
    previewRef = useRef<HTMLDialogElement>(null),
    closeRef = useRef<HTMLDialogElement>(null),
    discardRef = useRef<HTMLDialogElement>(null),
    categoryRef = useRef<HTMLDialogElement>(null);
  const [session, setSession] = useState<AuthSession | null | undefined>(
      undefined,
    ),
    [state, setState] = useState<FormState>(empty),
    [original, setOriginal] = useState(""),
    [task, setTask] = useState<TaskDetail | null | undefined>(
      mode === "edit" ? undefined : null,
    ),
    [serverTask, setServerTask] = useState<PersistedForgeTask | null>(null),
    [categoryOptions, setCategoryOptions] = useState<ForgeReferenceOption[]>([]),
    [skillOptions, setSkillOptions] = useState<ForgeReferenceOption[]>([]),
    [errors, setErrors] = useState<Record<string, string>>({}),
    [categoriesLoading, setCategoriesLoading] = useState(true),
    [categoriesError, setCategoriesError] = useState(""),
    [files, setFiles] = useState<File[]>([]),
    [attachments, setAttachments] = useState<TaskAttachment[]>([]),
    [busy, setBusy] = useState(false),
    [notice, setNotice] = useState(""),
    [pendingCategory, setPendingCategory] = useState(""),
    [pendingCategoryGroup, setPendingCategoryGroup] = useState<string | null>(null),
    [draftIdentity, setDraftIdentity] = useState<{
      id: string;
      slug: string;
      createdAt: string;
    } | null>(null);
  const [profileReady,setProfileReady]=useState(mode==="edit");
  useEffect(() => {
    void readAuthSession().then((value) => {
      setSession(value);
      if (!value) {
        router.replace(
          `/auth/required?next=${encodeURIComponent(mode === "create" ? "/tasks/new" : `/tasks/${identifier}/edit`)}`,
        );
        return;
      }
      if(mode==="create")void getForgeProfile().then(p=>{if(!forgeRoleComplete(p,"publisher"))router.replace("/dashboard/tasks/publisher/profile?next=%2Ftasks%2Fnew");else setProfileReady(true);}).catch(()=>setNotice("Publisher profile could not be checked. Please retry."));
      void loadCategories();
      void getForgeSkills().then(setSkillOptions).catch(() => setNotice("Required skills could not be loaded. Try again."));
      if (mode === "edit" && identifier) {
        void getForgeTaskForEdit(identifier).then(async (persisted) => {
          if(persisted.status==="draft"&&!forgeRoleComplete(await getForgeProfile(),"publisher")){router.replace(`/dashboard/tasks/publisher/profile?next=${encodeURIComponent(`/tasks/${persisted.id}/edit`)}`);return;}
          const found = taskDetailFromPersisted(persisted, value.fullName);
          const initial = initialFromPersisted(persisted);
          setTask(found); setServerTask(persisted); setState(initial); setOriginal(JSON.stringify(initial));
          void listTaskAttachments(persisted.id).then(setAttachments).catch(() => setNotice("Supporting files could not be loaded. Retry before changing attachments."));
          setDraftIdentity({ id: persisted.id, slug: persisted.slug, createdAt: persisted.createdAt });
        }).catch((error: unknown) => {
          setTask(null);
          setNotice(error instanceof TaskApiError ? error.message : "This task could not be loaded.");
        });
      } else {
        const draft = readAuthoredTasks().find(
          (item) => item.status === "draft" && item.ownerEmail === value.email,
        );
        if (draft) {
          const initial = initialFromTask({ ...draft, status: "open" });
          setState(initial);
          setOriginal(JSON.stringify(initial));
          setDraftIdentity({
            id: draft.id,
            slug: draft.slug,
            createdAt: draft.createdAt,
          });
          setNotice("Your latest browser-local draft has been restored.");
        } else setOriginal(JSON.stringify(empty));
      }
    });
  }, [identifier, mode, router]);
  async function loadCategories() {
    setCategoriesLoading(true); setCategoriesError("");
    try { setCategoryOptions(await getForgeTaskCategories()); }
    catch { setCategoriesError("Task categories could not be loaded. Try again."); }
    finally { setCategoriesLoading(false); }
  }
  const category =
    state.categoryId === "custom"
      ? customTaskCategory
      : taskAuthoringCategories.find((item) => item.id === state.categoryId) ?? (() => {
          const option = categoryOptions.find((item) => item.slug === state.categoryId);
          return option ? { id: option.slug, label: option.name, group: "", fields: [] } : undefined;
        })();
  const attributeDefinitions=categoryOptions.find(option=>option.slug===state.categoryId)?.attributes??[];
  const aliases=(definition:CategoryAttribute)=>{const typed=definition.validation?.typed as {legacyKeys?:unknown}|undefined;return [definition.key,...(Array.isArray(typed?.legacyKeys)?typed.legacyKeys.filter((key):key is string=>typeof key==="string"):[])]};
  const fieldDefinition=(field:{id:string;label:string})=>attributeDefinitions.find(definition=>definition.id===field.id||aliases(definition).includes(field.id)||definition.label.trim().toLocaleLowerCase()===field.label.trim().toLocaleLowerCase());
  const categoryFields=[...(category?.fields??[]),...attributeDefinitions.filter(definition=>!category?.fields.some(field=>fieldDefinition(field)?.id===definition.id)).map(definition=>({id:definition.id,label:definition.label,type:"text" as const,required:definition.isRequired}))];
  function originalField(field:{id:string;label:string}){
    if(serverTask?.categorySlug!==state.categoryId)return undefined;
    const definition=fieldDefinition(field),values=serverTask.categoryFields??{};
    return definition?values[definition.id]??aliases(definition).map(key=>values[key]).find(value=>value!==undefined)??values[field.id]:values[field.id];
  }
  function fieldCaption(field:{id:string;label:string}){return state.categoryFields[field.id]??attributeCaption(originalField(field)??null)}
  function typedPayload(){
    const previous=serverTask?.categorySlug===state.categoryId?serverTask.categoryFields??{}:{};
    const payload:Record<string,TypedValue>={...previous};
    for(const field of categoryFields){const definition=fieldDefinition(field);
      if(definition&&Object.hasOwn(state.typedCategoryFields??{},field.id)){
        for(const key of [field.id,...aliases(definition)])delete payload[key];
        payload[definition.id]=attributePayload(attributeSpec(definition),state.typedCategoryFields![field.id]) as TypedValue;
      }else if(!definition||!Object.hasOwn(previous,definition.id)&&!aliases(definition).some(key=>Object.hasOwn(previous,key))){if(fieldCaption(field))payload[field.id]=fieldCaption(field);}
    }
    return payload;
  }

  const dirty = JSON.stringify(state) !== original;
  const categoryGroupId = state.categoryGroupId || forgeCategoryParentId(categoryOptions, state.categoryId);
  const editable =
    mode === "create" ||
    Boolean(
      task &&
        session &&
        serverTask &&
        ["draft", "published", "receiving_proposals"].includes(serverTask.status),
    );
  const previewTask = useMemo<TaskDetail>(
    () => ({
      id: task?.id ?? "preview-task",
      slug: task?.slug ?? "preview-task",
      title: state.title || "Your task title",
      description:
        state.description || "Your task description will appear here.",
      category:
        state.categoryId === "custom"
          ? state.customCategoryName || "Other"
          : categoryOptions.find((item) => item.slug === state.categoryId)?.name ?? broadCategory(category),
      skills: state.skills.length ? state.skills : ["Required skill"],
      budget: Number(state.budget) || 0,
      deadline: state.deadline || "2026-12-01",
      status: task?.status ?? "open",
      owner: session?.fullName || "Task owner",
      arrangement: "Remote",
      locality: task?.locality ?? "Lahore",
      createdAt: task?.createdAt ?? new Date().toISOString(),
      expectedDeliverable: state.expectedDeliverable || "Expected deliverable",
      requirements: [
        state.capability,
        ...Object.entries(state.categoryFields)
          .filter(([, value]) => value)
          .map(
            ([id, value]) =>
              `${category?.fields.find((field) => field.id === id)?.label}: ${value}`,
          ),
      ].filter(Boolean),
      submissionExpectation:
        state.submissionExpectation || "Submission expectations",
    }),
    [category, categoryOptions, session, state, task],
  );
  function set<K extends keyof FormState>(key: K, value: FormState[K]) {
    setState((current) => ({ ...current, [key]: value }));
    setErrors((current) => {
      const next = { ...current };
      delete next[key];
      return next;
    });
  }
  function validate() {
    const next: Record<string, string> = {};
    if (state.title.trim().length < 10)
      next.title = "Use at least 10 characters for a clear task title.";
    if (state.description.trim().length < 30)
      next.description =
        "Describe the problem and context in at least 30 characters.";
    if (!state.categoryId) next.categoryId = "Choose a task category.";
    if (state.categoryId === "custom" && !state.customCategoryName.trim())
      next.customCategoryName = "Name the custom category.";
    if (!state.skills.length) next.skills = "Add at least one required skill.";
    if (state.expectedDeliverable.trim().length < 10)
      next.expectedDeliverable = "Explain what the solver should deliver.";
    if (state.capability.trim().length < 10)
      next.capability = "Describe the necessary experience or capability.";
    if (!state.submissionExpectation.trim())
      next.submissionExpectation =
        "Explain how the deliverable should be submitted.";
    if (!state.deadline || state.deadline <= today)
      next.deadline = "Choose a future deadline.";
    if (!Number.isFinite(Number(state.budget)) || Number(state.budget) <= 0)
      next.budget = "Enter a compensation amount greater than zero.";
    categoryFields
      .filter((field) => field.required)
      .forEach((field) => {
        if (!fieldCaption(field).trim())
          next[`category-${field.id}`] = `${field.label} is required.`;
      });
    setErrors(next);
    if (Object.keys(next).length) {
      queueMicrotask(() => summaryRef.current?.focus());
      return false;
    }
    return true;
  }
  function record(status: "draft" | "open") {
    if (!session) return null;
    const now = new Date().toISOString(),
      id = task?.id ?? draftIdentity?.id ?? `task-local-${Date.now()}`,
      slug =
        task?.slug ??
        draftIdentity?.slug ??
        `${slugifyTask(state.title)}-${Date.now().toString().slice(-6)}`;
    return {
      ...previewTask,
      id,
      slug,
      owner: session.fullName,
      ownerEmail: session.email,
      authoringCategory: state.categoryId,
      customCategoryName: state.customCategoryName || undefined,
      experience: state.experience,
      capability: state.capability,
      duration: state.duration,
      budgetType: state.budgetType,
      compensationConditions: state.compensationConditions,
      categoryFields: state.categoryFields,
      status,
      updatedAt: now,
      createdAt: task?.createdAt ?? draftIdentity?.createdAt ?? now,
    } satisfies AuthoredTask;
  }
  async function save(kind: "draft" | "publish" | "changes") {
    if (busy) return;
    if (!session) return;
    const invalidFile = files.find((file) => file.size <= 0 || file.size > 5 * 1024 * 1024 || !["application/pdf", "image/png", "image/jpeg", "image/webp"].includes(file.type));
    if (invalidFile || files.length + attachments.length > 10) {
      setNotice(invalidFile ? `${invalidFile.name}: choose a PDF, PNG, JPEG or WebP between 1 byte and 5 MB.` : "A task supports up to 10 attachments.");
      return;
    }
    const { skillIds, customSkills } = partitionForgeSkills(state.skills, skillOptions);
    const selectedCategory = categoryOptions.find((item) => item.slug === state.categoryId);
    if (!selectedCategory) {
      setErrors({ categoryId: "This task category is not available in the database yet." });
      return;
    }
    if (kind !== "draft" && !validate()) return;
    if (kind === "draft" && !state.title.trim()) {
      setErrors({ title: "Add a title before saving a draft." });
      summaryRef.current?.focus();
      return;
    }
    const value = record(kind === "draft" ? "draft" : "open");
    if (!value) return;
    setBusy(true);
    setNotice("");
    try {
      if (customSkills.length && !(await getForgeTaskSkillSupport()).customSkills) {
        throw new Error("Custom task skills are not enabled on this API yet. Your form has not been saved.");
      }
      const saved = serverTask;
      const persisted = await (saved
        ? updateForgeTask(saved.id, {
            locationId:state.locationId,clearLocation:state.clearLocation,title: state.title, categoryId: selectedCategory.id, skillIds, customSkills, categoryFields: typedPayload(), compensationConditions: state.compensationConditions,
            description: state.description, expectedDeliverable: state.expectedDeliverable,
            requirements: state.capability.split("\n").map((item) => item.trim()).filter(Boolean),
            submissionExpectation: state.submissionExpectation, budgetType: state.budgetType === "Hourly" ? "hourly" : "fixed",
            budgetAmount: Number(state.budget), currency: "PKR", deadline: `${state.deadline}T23:59:59Z`,
            duration: state.duration, experienceLevel: state.experience.toLowerCase() as "beginner" | "intermediate" | "expert",
            arrangement: "remote", publicationState: kind === "draft" ? "draft" : "published", version: saved.version,
          })
        : createForgeTask({
            locationId:state.locationId,clearLocation:state.clearLocation,title: state.title, categoryId: selectedCategory.id, skillIds, customSkills, categoryFields: typedPayload(), compensationConditions: state.compensationConditions,
            description: state.description, expectedDeliverable: state.expectedDeliverable,
            requirements: state.capability.split("\n").map((item) => item.trim()).filter(Boolean),
            submissionExpectation: state.submissionExpectation, budgetType: state.budgetType === "Hourly" ? "hourly" : "fixed",
            budgetAmount: Number(state.budget), currency: "PKR", deadline: `${state.deadline}T23:59:59Z`,
            duration: state.duration, experienceLevel: state.experience.toLowerCase() as "beginner" | "intermediate" | "expert",
            arrangement: "remote", publicationState: kind === "draft" ? "draft" : "published",
          }));
      const stored = { ...value, id: persisted.id, slug: persisted.slug, createdAt: persisted.createdAt, updatedAt: persisted.updatedAt };
      saveAuthoredTask(stored);
      setServerTask(persisted);
      for (const file of files) {
        setNotice(`Uploading ${file.name}…`);
        const uploaded = await uploadTaskAttachment(persisted.id, file);
        setAttachments((current) => [...current, uploaded]);
        setFiles((current) => current.filter((item) => item !== file));
      }
      setDraftIdentity({ id: persisted.id, slug: persisted.slug, createdAt: persisted.createdAt });
      setTask(taskDetailFromPersisted(persisted, session.fullName));
      setOriginal(JSON.stringify(state));
      setNotice(kind === "draft" ? "Draft saved securely." : "Task saved securely.");
      if (kind !== "draft") router.push(`/tasks/${persisted.slug}`);
    } catch (error) {
      if (error instanceof TaskApiError && error.fields) setErrors(Object.fromEntries(Object.entries(error.fields).map(([field, messages]) => [field, messages[0] ?? "Invalid value."])));
      setNotice(error instanceof Error ? error.message : "The task could not be saved.");
      summaryRef.current?.focus();
    } finally { setBusy(false); }
  }
  function preview() {
    if (validate()) previewRef.current?.showModal();
  }
  function cancel() {
    if (dirty) discardRef.current?.showModal();
    else
      router.push(mode === "edit" && task ? `/tasks/${task.slug}` : "/tasks");
  }
  function selectCategory(value: string) {
    if (value === state.categoryId) return;
    setPendingCategoryGroup(null);
    if (Object.values(state.categoryFields).some(Boolean)) {
      setPendingCategory(value);
      categoryRef.current?.showModal();
    } else set("categoryId", value);
  }
  function selectCategoryGroup(value: string) {
    if (value === categoryGroupId) return;
    if (Object.values(state.categoryFields).some(Boolean)) {
      setPendingCategory(""); setPendingCategoryGroup(value);
      categoryRef.current?.showModal();
    } else {
      setState((current) => ({ ...current, categoryGroupId: value, categoryId: "", categoryFields: {},typedCategoryFields:{} }));
      setErrors((current) => { const next = { ...current }; delete next.categoryId; return next; });
    }
  }
  if (session === undefined || task === undefined || (session && !profileReady))
    return (
      <PublicShell>
        <div className="task-author-loading">{notice&&<p role="alert">{notice}<button type="button" onClick={()=>window.location.reload()}>Retry profile check</button></p>}Loading task editor…</div>
      </PublicShell>
    );
  if (!session)
    return (
      <PublicShell>
        <div className="task-author-loading">Redirecting to sign in…</div>
      </PublicShell>
    );
  if (mode === "edit" && !task)
    return (
      <State
        title="Task not found"
        body="This task cannot be loaded for editing."
        href="/tasks/browse"
        label="Browse Tasks"
      />
    );
  if (mode === "edit" && task && !editable)
    return (
      <State
        title="You cannot edit this task"
        body={
          task.status !== "open"
            ? "Only open tasks can be edited in the current lifecycle."
            : "The current signed-in account does not own this task."
        }
        href={`/tasks/${task.slug}`}
        label="Return to Task Details"
      />
    );
  return (
    <PublicShell>
      <div className="task-author">
        <div className="page-container">
          <header>
            <p className="section-kicker">Task &amp; Soft Skills Marketplace</p>
            <h1>
              {mode === "create" ? "Post a focused task" : "Edit your task"}
            </h1>
            <p>
              {mode === "create"
                ? "Describe one specific problem and the outcome you need."
                : `Editing ${task?.title}`}
            </p>
            {mode === "edit" && task && (
              <p className="task-author-status">
                Current status:{" "}
                <strong>{task.status.replaceAll("-", " ")}</strong>
              </p>
            )}
          </header>
          {Object.keys(errors).length > 0 && (
            <div
              ref={summaryRef}
              tabIndex={-1}
              className="task-error-summary"
              role="alert"
            >
              <h2>Review these details</h2>
              <ul>
                {Object.entries(errors).map(([key, message]) => (
                  <li key={key}>
                    <a href={`#${key}`}>{message}</a>
                  </li>
                ))}
              </ul>
            </div>
          )}
          <form
            onSubmit={(event: FormEvent) => {
              event.preventDefault();
              void save(mode === "create" ? "publish" : "changes");
            }}
            noValidate
          >
            <section>
              <h2>Basic details</h2>
              <Field id="title" label="Task title" error={errors.title}>
                <input
                  id="title"
                  maxLength={100}
                  value={state.title}
                  onChange={(event) => set("title", event.target.value)}
                />
              </Field>
              <div><span>Optional public location</span><LocationSelector value={state.locationId} onApply={location=>setState(old=>({...old,locationId:location?.id??null,clearLocation:!location}))}/><small>Remote tasks remain discoverable across locations.</small></div>
                      <TaskCategoryPicker options={categoryOptions} value={state.categoryId}
                groupId={categoryGroupId} onGroupChange={selectCategoryGroup}
                onChange={selectCategory} loading={categoriesLoading}
                error={categoriesError} onRetry={() => void loadCategories()} validationError={errors.categoryId} />
              {state.categoryId === "custom" && (
                <Field
                  id="customCategoryName"
                  label="Custom category name"
                  error={errors.customCategoryName}
                >
                  <input
                    id="customCategoryName"
                    value={state.customCategoryName}
                    onChange={(event) =>
                      set("customCategoryName", event.target.value)
                    }
                  />
                </Field>
              )}
              <Field
                id="description"
                label="Description"
                error={errors.description}
                help="Explain the current situation, problem, context, and what needs to be done."
              >
                <textarea
                  id="description"
                  rows={7}
                  value={state.description}
                  onChange={(event) => set("description", event.target.value)}
                />
              </Field>
            </section>
            <section>
              <h2>Skills and requirements</h2>
              <TaskSkillEntry value={state.skills} onChange={(skills) => {
                set("skills", skills);
                setErrors((current) => { const next = { ...current }; delete next.skillIds; delete next.customSkills; return next; });
              }}
                suggestions={forgeSkillSuggestions(state.categoryId, categoryOptions, skillOptions)} error={errors.skills ?? errors.skillIds ?? errors.customSkills} />
              <Field
                id="expectedDeliverable"
                label="Expected output"
                error={errors.expectedDeliverable}
                help="What should the solver send when the task is complete?"
              >
                <textarea
                  id="expectedDeliverable"
                  rows={4}
                  value={state.expectedDeliverable}
                  onChange={(event) =>
                    set("expectedDeliverable", event.target.value)
                  }
                />
              </Field>
              <div className="task-form-row">
                <Field id="experience" label="Experience level">
                  <ThemeSelect
                    id="experience"
                    value={state.experience}
                    onChange={(event) =>
                      set("experience", event.target.value as TaskExperience)
                    }
                  >
                    <option>Beginner</option>
                    <option>Intermediate</option>
                    <option>Expert</option>
                  </ThemeSelect>
                </Field>
                <Field
                  id="capability"
                  label="Necessary experience / capability"
                  error={errors.capability}
                >
                  <textarea
                    id="capability"
                    rows={3}
                    value={state.capability}
                    onChange={(event) => set("capability", event.target.value)}
                  />
                </Field>
              </div>
            </section>
            {category && (
              <section>
                <h2>{category.label} details</h2>
                <p>Only fields relevant to the selected category are shown.</p>
                <div className="task-specialized-grid">
                  {categoryFields.map((field) => { const definition=fieldDefinition(field);if(definition){const spec=attributeSpec(definition),value=Object.hasOwn(state.typedCategoryFields??{},field.id)?state.typedCategoryFields![field.id]:attributeInputValue(spec,originalField(field)??state.categoryFields[field.id]);return <DynamicAttributeField key={definition.id} definition={spec} value={value} legacy={value===null?fieldCaption(field):undefined} disabled={busy} error={errors[`category-${field.id}`]??errors[`categoryFields.${definition.id}`]} onChange={next=>setState(old=>({...old,typedCategoryFields:{...old.typedCategoryFields,[field.id]:next},categoryFields:{...old.categoryFields,[field.id]:attributeCaption(next)}}))}/>;}return (
                    <Field
                      key={field.id}
                      id={`category-${field.id}`}
                      label={field.label}
                      error={errors[`category-${field.id}`]}
                    >
                      {field.type === "textarea" ? (
                        <textarea
                          id={`category-${field.id}`}
                          rows={3}
                          value={state.categoryFields[field.id] ?? ""}
                          onChange={(event) =>
                            set("categoryFields", {
                              ...state.categoryFields,
                              [field.id]: event.target.value,
                            })
                          }
                        />
                      ) : field.type === "boolean" ? (
                        <ThemeSelect
                          id={`category-${field.id}`}
                          value={state.categoryFields[field.id] ?? ""}
                          onChange={(event) =>
                            set("categoryFields", {
                              ...state.categoryFields,
                              [field.id]: event.target.value,
                            })
                          }
                        >
                          <option value="">Choose</option>
                          <option>Yes</option>
                          <option>No</option>
                        </ThemeSelect>
                      ) : (
                        <input
                          id={`category-${field.id}`}
                          value={state.categoryFields[field.id] ?? ""}
                          onChange={(event) =>
                            set("categoryFields", {
                              ...state.categoryFields,
                              [field.id]: event.target.value,
                            })
                          }
                        />
                      )}
                    </Field>
                  );})}
                </div>
              </section>
            )}
            <section>
              <h2>Scope and submission</h2>
              <div className="task-form-row">
                <Field
                  id="deadline"
                  label="Task deadline"
                  error={errors.deadline}
                >
                  <input
                    id="deadline"
                    type="date"
                    min="2026-11-05"
                    value={state.deadline}
                    onChange={(event) => set("deadline", event.target.value)}
                  />
                </Field>
                <Field id="duration" label="Estimated duration">
                  <ThemeSelect
                    id="duration"
                    value={state.duration}
                    onChange={(event) =>
                      set("duration", event.target.value as TaskDuration)
                    }
                  >
                    <option>A few hours</option>
                    <option>Less than a day</option>
                    <option>1–3 days</option>
                    <option>About a week</option>
                  </ThemeSelect>
                </Field>
              </div>
              <Field
                id="submissionExpectation"
                label="Submission expectations"
                error={errors.submissionExpectation}
              >
                <textarea
                  id="submissionExpectation"
                  rows={4}
                  value={state.submissionExpectation}
                  onChange={(event) =>
                    set("submissionExpectation", event.target.value)
                  }
                />
              </Field>
              <div className="task-file-stage">
                <label htmlFor="attachments">Supporting material</label>
                <input
                  id="attachments"
                  type="file"
                  accept="image/jpeg,image/png,image/webp,application/pdf"
                  multiple
                  onChange={(event) =>
                    setFiles(
                      Array.from(event.target.files ?? []),
                    )
                  }
                />
                <p>
                  PNG, JPEG, WebP or PDF, up to 5 MB each and 10 files per task. Files upload after the task is saved.
                </p>
                {files.length > 0 && (
                  <ul>
                    {files.map((file) => (
                      <li key={`${file.name}-${file.lastModified}`}>{file.name}</li>
                    ))}
                  </ul>
                )}
                {attachments.map((attachment) => <div key={attachment.id}>
                  <button type="button" onClick={() => { if (serverTask) void downloadTaskAttachment(serverTask.id, attachment).catch((error: unknown) => setNotice(error instanceof Error ? error.message : "Download failed.")); }}>{attachment.name}</button>
                  <button type="button" disabled={busy} onClick={async () => { if (!serverTask || !await confirmAction(`Remove ${attachment.name}?`)) return; setBusy(true); void removeTaskAttachment(serverTask.id, attachment.id).then(() => setAttachments((current) => current.filter((item) => item.id !== attachment.id))).catch(() => setNotice("Attachment could not be removed.")).finally(() => setBusy(false)); }}>Remove</button>
                </div>)}
              </div>
            </section>
            <section>
              <h2>Compensation</h2>
              <div className="task-compensation-row">
                {mode==="edit" && serverTask?.budgetType==="hourly" ? <Field id="budgetType" label="Historical compensation type">
                  <ThemeSelect
                    id="budgetType"
                    value={state.budgetType}
                    onChange={(event) =>
                      set("budgetType", event.target.value as TaskBudgetType)
                    }
                  >
                    <option>Fixed price</option>
                    <option>Hourly</option>
                  </ThemeSelect>
                </Field> : <p>Fixed offered price (PKR)</p>}
                <Field id="budget" label="Amount (PKR)" error={errors.budget}>
                  <input
                    id="budget"
                    inputMode="numeric"
                    value={state.budget}
                    onChange={(event) => set("budget", event.target.value)}
                  />
                </Field>
                <Field id="currency" label="Currency">
                  <input id="currency" value="PKR" readOnly />
                </Field>
              </div>
              <Field id="compensationConditions" label="Relevant conditions">
                <textarea
                  id="compensationConditions"
                  rows={3}
                  value={state.compensationConditions}
                  onChange={(event) =>
                    set("compensationConditions", event.target.value)
                  }
                />
              </Field>
            </section>
            <div className="task-author-actions">
              {mode === "create" && (
                <button
                  className="button button--secondary"
                  type="button"
                  disabled={busy}
                  onClick={() => void save("draft")}
                >
                  {busy ? "Saving…" : "Save Draft"}
                </button>
              )}
              <button
                className="button button--secondary"
                type="button"
                onClick={preview}
              >
                Preview Task
              </button>
              <button
                className="button button--primary"
                type="submit"
                disabled={busy}
              >
                {busy
                  ? "Saving…"
                  : mode === "create"
                    ? "Publish Task"
                    : "Save Changes"}
              </button>
              <button className="task-cancel" type="button" onClick={cancel}>
                Cancel
              </button>
              {mode === "edit" && task?.status === "open" && (
                <button
                  className="task-close"
                  type="button"
                  onClick={() => closeRef.current?.showModal()}
                >
                  Close Task
                </button>
              )}
            </div>
          </form>
          {notice && (
            <div role="status" className="task-author-notice">
              {notice}
            </div>
          )}
          <dialog ref={previewRef} className="task-preview-dialog">
            <div className="task-preview-head">
              <div>
                <p className="section-kicker">Unsaved preview</p>
                <h2>How this task will appear</h2>
              </div>
              <button
                type="button"
                onClick={() => previewRef.current?.close()}
                aria-label="Close preview"
              >
                ×
              </button>
            </div>
            <h3>Task card</h3>
            <TaskCard task={previewTask} />
            <div className="task-full-preview">
              <h3>Full detail preview</h3>
              <p className="section-kicker">
                {previewTask.category} · {state.experience}
              </p>
              <h2>{previewTask.title}</h2>
              <p>{previewTask.description}</p>
              <dl>
                <div>
                  <dt>Expected deliverable</dt>
                  <dd>{previewTask.expectedDeliverable}</dd>
                </div>
                <div>
                  <dt>Deadline</dt>
                  <dd>{previewTask.deadline}</dd>
                </div>
                <div>
                  <dt>Compensation</dt>
                  <dd>
                    PKR {previewTask.budget.toLocaleString()} ·{" "}
                    {state.budgetType}
                  </dd>
                </div>
                <div>
                  <dt>Submission</dt>
                  <dd>{previewTask.submissionExpectation}</dd>
                </div>
              </dl>
              {category && (
                <ul>
                  {categoryFields
                    .filter((field) => fieldCaption(field))
                    .map((field) => (
                      <li key={field.id}>
                        <strong>{field.label}:</strong>{" "}
                        {fieldCaption(field)}
                      </li>
                    ))}
                </ul>
              )}
            </div>
          </dialog>
          <dialog ref={discardRef} className="task-confirm-dialog">
            <h2>Discard unsaved changes?</h2>
            <p>Your changes have not been saved in this browser.</p>
            <div>
              <button
                className="button button--secondary"
                type="button"
                onClick={() => discardRef.current?.close()}
              >
                Keep editing
              </button>
              <button
                className="button button--danger"
                type="button"
                onClick={() =>
                  router.push(
                    mode === "edit" && task ? `/tasks/${task.slug}` : "/tasks",
                  )
                }
              >
                Discard changes
              </button>
            </div>
          </dialog>
          <dialog ref={closeRef} className="task-confirm-dialog">
            <h2>Close this task?</h2>
            <p>
              Closing stops normal new proposals. This browser-local change
              cannot be undone from this page.
            </p>
            <div>
              <button
                className="button button--secondary"
                type="button"
                onClick={() => closeRef.current?.close()}
              >
                Cancel
              </button>
              <button
                className="button button--danger"
                type="button"
                onClick={() => {
                  if (task && session) {
                    if (!findAuthoredTask(task.id)) {
                      const value = record("open");
                      if (value) saveAuthoredTask(value);
                    }
                    if (closeAuthoredTask(task.id, session.email))
                      router.push(`/tasks/${task.slug}`);
                  }
                }}
              >
                Confirm closure
              </button>
            </div>
          </dialog>
          <dialog ref={categoryRef} className="task-confirm-dialog">
            <h2>Change task category?</h2>
            <p>
              Category-specific details already entered will be cleared because
              the next category uses different fields.
            </p>
            <div>
              <button
                className="button button--secondary"
                type="button"
                onClick={() => categoryRef.current?.close()}
              >
                Keep current category
              </button>
              <button
                className="button button--danger"
                type="button"
                onClick={() => {
                  setState((current) => ({
                    ...current,
                    categoryId: pendingCategory,
                      categoryGroupId: pendingCategoryGroup ?? current.categoryGroupId,
                    categoryFields: {},typedCategoryFields:{},
                  }));
                  setPendingCategory("");
                  setPendingCategoryGroup(null);
                  categoryRef.current?.close();
                }}
              >
                Change and clear details
              </button>
            </div>
          </dialog>
        </div>
      </div>
    </PublicShell>
  );
}
function Field({
  id,
  label,
  error,
  help,
  children,
}: {
  id: string;
  label: string;
  error?: string;
  help?: string;
  children: ReactNode;
}) {
  return (
    <div className={`task-author-field${error ? " has-error" : ""}`}>
      <label htmlFor={id}>{label}</label>
      {children}
      {help && <p>{help}</p>}
      {error && (
        <p id={`${id}-error`} role="alert">
          {error}
        </p>
      )}
    </div>
  );
}
function State({
  title,
  body,
  href,
  label,
}: {
  title: string;
  body: string;
  href: string;
  label: string;
}) {
  return (
    <PublicShell>
      <div className="page-container task-author-state">
        <p className="section-kicker">Task authoring</p>
        <h1>{title}</h1>
        <p>{body}</p>
        <Link className="button button--primary" href={href}>
          {label}
        </Link>
      </div>
    </PublicShell>
  );
}
