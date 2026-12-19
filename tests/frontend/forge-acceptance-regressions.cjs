// Node/React structural regression checks; no browser credentials or database writes.
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const { createRequire } = require("node:module");
require.extensions[".css"] = () => {};
const root = path.resolve(__dirname, "../..");
const web = path.join(root, "apps/web");
const installed = createRequire(path.join(web, "package.json"));
const ts = installed("typescript");
const React = installed("react");
const { renderToStaticMarkup } = installed("react-dom/server");
for (const extension of [".ts", ".tsx"]) require.extensions[extension] = (module, filename) => {
  const compiled = ts.transpileModule(fs.readFileSync(filename, "utf8"), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022, jsx: ts.JsxEmit.ReactJSX }, fileName: filename,
  });
  module._compile(compiled.outputText, filename);
};
require.extensions[".css"] = () => {};
const component = name => require(path.join(web, "src/components/tasks", name));
const { ProposalAnalyticsContent } = component("proposal-analytics-content.tsx");
const { WorkroomProgressPanel } = component("workroom-progress-panel.tsx");
const { TaskFeedbackPanel } = component("task-feedback-panel.tsx");
const { ForgeFeedbackContent } = require(path.join(web, "src/components/account/forge-feedback-content.tsx"));
const { workroomPermissions } = require(path.join(web, "src/services/task-workroom-permissions.ts"));
const { readProposalAnalytics } = require(path.join(web, "src/services/proposal-analytics-contract.ts"));
const render = (type, props) => renderToStaticMarkup(React.createElement(type, props));
const noop = () => {};
const empty = { totalSubmitted: 0, decidedCount: 0, acceptanceRate: null, rejectionRate: null, pendingPercentage: null, statuses: [], activity: [], compensationGroups: [] };
const populated = { ...empty, totalSubmitted: 2, decidedCount: 1, acceptanceRate: 100, rejectionRate: 0, pendingPercentage: 0,
  statuses: [{ label: "accepted", value: 1 }, { label: "withdrawn", value: 1 }], activity: [{ label: "2026-W50", value: 2 }],
  compensationGroups: [{ label: "PKR / fixed", statistics: { count: 2, mean: 150, median: 150 }, box: { available: false, reason: "At least four comparable observations are required.", statistics: { count: 2, maximum: 200 }, outliers: [] } }] };
for (const [state, props] of Object.entries({
  loading: { data: null, loading: true, error: "" },
  error: { data: null, loading: false, error: "Analytics service unavailable" },
  empty: { data: empty, loading: false, error: "" },
  ready: { data: populated, loading: false, error: "" },
})) {
  const html = render(ProposalAnalyticsContent, { ...props, onRetry: noop });
  assert.equal((html.match(/<svg\b/g) || []).length, 5, `${state}: all five chart frames remain mounted`);
  for (const label of ["Your proposal statistics", "Proposal statuses", "Proposal submission activity", "Proposed compensation distribution", "UTC week"]) assert.ok(html.includes(label));
  assert.ok(html.includes(`data-state="${state}"`));
  if (state === "error") { assert.ok(html.includes("Retry analytics")); assert.ok(!html.includes("No proposals have been submitted yet")); }
  if (state === "loading") assert.ok(!html.includes("No proposals have been submitted yet"));
  if (state === "ready") { assert.ok(html.includes("At least four comparable observations")); assert.ok(html.includes("accepted: 1")); }
}
assert.deepEqual(readProposalAnalytics(empty), empty);
assert.deepEqual(readProposalAnalytics(populated), populated);
const sufficient = { ...populated, totalSubmitted: 4, statuses: [{ label: "accepted", value: 1 }, { label: "withdrawn", value: 3 }], activity: [{ label: "2026-W50", value: 4 }], compensationGroups: [{ label: "PKR / fixed", statistics: { count: 4, mean: 250, median: 250 }, box: {
  available: true, statistics: { count: 4, q1: 175, median: 250, q3: 325, maximum: 400 }, lowerWhisker: 100, upperWhisker: 400, outliers: [],
} }] };
assert.deepEqual(readProposalAnalytics(sufficient), sufficient);
assert.ok(render(ProposalAnalyticsContent, { data: sufficient, loading: false, error: "", onRetry: noop }).includes('fill="#E2F0F0"'), "Sufficient comparable data draws the actual box");
for (const invalid of [{}, { ...empty, compensationGroups: undefined }, { ...empty, statuses: [{ label: "pending", value: NaN }] }, { ...empty, acceptanceRate: 101 }]) {
  assert.throws(() => readProposalAnalytics(invalid), /unsupported response/);
}
const note = { id: "note-1", taskId: "task-1", type: "progress-note", actorName: "Selected solver", occurredAt: "2026-12-11T10:00:00Z", detail: "Layout complete. <script>must remain text</script>" };
const progressProps = { activity: [note], canPost: true, busy: false, value: "Update", onChange: noop, onSave: noop };
const editable = render(WorkroomProgressPanel, progressProps);
assert.ok(editable.includes('id="forge-progress-note"'));
assert.ok(editable.includes("Post progress update"));
assert.ok(editable.includes("Selected solver"));
assert.ok(editable.includes('dateTime="2026-12-11T10:00:00Z"'));
assert.ok(editable.includes("&lt;script&gt;"));
assert.ok(!editable.includes("<script>"));
const readOnly = render(WorkroomProgressPanel, { ...progressProps, canPost: false });
assert.ok(!readOnly.includes("<textarea"));
assert.ok(readOnly.includes("Layout complete."));
const statuses = ["solver-selected", "in-progress", "submitted", "revision", "completed", "cancelled", "closed"];
let cases = 0;
for (const status of statuses) for (const assignmentStatus of ["active", "completed", "cancelled", "disputed"]) for (const role of ["owner", "solver", "unauthorized"]) {
  const permissions = workroomPermissions({ role, assignmentStatus, room: { status } });
  const expected = role !== "unauthorized" && assignmentStatus === "active" && ["solver-selected", "in-progress", "submitted", "revision"].includes(status);
  assert.equal(permissions.canPostProgress, expected);
  assert.equal(permissions.canManageFiles, expected);
  assert.equal(permissions.canSubmitWork, expected && role === "solver" && status !== "submitted");
  cases++;
}
console.log(`PASS: four analytics render states, invalid response guards, progress author/time/content and ${cases} role/lifecycle cases.`);
console.log("These are React markup/contract checks; browser layout and authenticated persistence acceptance remain separate.");

const review = { id: "review-1", rating: 5, comment: "Completed <script>safe text</script>", status: "published", isOwn: false, authorName: "Publisher", createdAt: "2026-12-11T13:00:00Z" };
const publishedFeedback = render(TaskFeedbackPanel, { reviews: [review], pendingReceivedCount: 0 });
for(const label of ["Received feedback", "Your feedback", "Publisher", "5/5", "Published", "&lt;script&gt;"]) assert.ok(publishedFeedback.includes(label));
assert.ok(publishedFeedback.includes('dateTime="2026-12-11T13:00:00Z"'));
const pendingFeedback = render(TaskFeedbackPanel, { reviews: [], pendingReceivedCount: 1 });
assert.ok(pendingFeedback.includes("Received feedback is awaiting moderation"));
assert.ok(!pendingFeedback.includes("5/5") && !pendingFeedback.includes(review.comment));
const hiddenPeer = render(TaskFeedbackPanel, { reviews: [{ ...review, status: "pending" }], pendingReceivedCount: 1 });
assert.ok(!hiddenPeer.includes("Completed") && !hiddenPeer.includes("5/5"));
const ownFeedback = render(TaskFeedbackPanel, { reviews: [{ ...review, isOwn: true, status: "pending" }], pendingReceivedCount: 0, children: React.createElement("button", null, "Submit new review") });
assert.ok(ownFeedback.includes("Awaiting moderation")); assert.ok(!ownFeedback.includes("Submit new review"));
const emptyFeedback = render(TaskFeedbackPanel, { reviews: [], pendingReceivedCount: 0, children: React.createElement("button", null, "Submit new review") });
assert.ok(emptyFeedback.includes("No published feedback") && emptyFeedback.includes("Submit new review"));
console.log("PASS: five feedback states covering published author/time/content, pending recipient privacy, defensive pending filtering, author state/duplicate-control suppression and empty state.");
const accountData = { items: [{ ...review, taskId: "task-1", taskTitle: "Actual task" }], counts: { received: 1, submitted: 0, pending: 0, awaitingPublication: 0 }, page: 1, pageSize: 20, total: 1 };
for(const tab of ["received", "submitted", "pending"]) {
  const html=render(ForgeFeedbackContent,{data:accountData,tab,loading:false,error:"",onRetry:noop});
  assert.ok(html.includes("Actual task")&&html.includes("/dashboard/tasks/work/task-1"));
  if(tab==="pending")assert.ok(!html.includes("5/5")&&html.includes("Leave task feedback"));
}
const accountPending=render(ForgeFeedbackContent,{data:{...accountData,items:[],counts:{...accountData.counts,received:0,awaitingPublication:1}},tab:"received",loading:false,error:"",onRetry:noop});
assert.ok(accountPending.includes("awaiting moderation")&&!accountPending.includes("5/5"));
assert.ok(render(ForgeFeedbackContent,{data:null,tab:"received",loading:true,error:"",onRetry:noop}).includes("Loading FORGE feedback"));
assert.ok(render(ForgeFeedbackContent,{data:null,tab:"received",loading:false,error:"Service unavailable",onRetry:noop}).includes("Retry feedback"));
console.log("PASS: six account feedback tab/loading/error/pending render cases; eligible tasks do not render ratings.");
// Supply only Next's navigation context/link adapter; exercise the actual shared nav markup.
const Module=require("node:module"),loadModule=Module._load;
let navPath="/tasks";
Module._load=function(id,parent,isMain){
  if(id==="next/navigation")return {usePathname:()=>navPath};
  if(id==="next/link")return {__esModule:true,default:({href,children,...props})=>React.createElement("a",{href,...props},children)};
  return loadModule.call(this,id,parent,isMain);
};
let TaskDashboardNav;
try { ({TaskDashboardNav}=component("task-dashboard-nav.tsx")); } finally { Module._load=loadModule; }
for(const [pathname,active] of [["/tasks",null],["/dashboard","/dashboard"],["/dashboard/tasks/posted","/dashboard/tasks/posted"],["/dashboard/tasks/posted/task-1/proposals","/dashboard/tasks/posted"],["/dashboard/tasks/proposals","/dashboard/tasks/proposals"],["/dashboard/tasks/posted-other",null]]) {
  navPath=pathname;const html=render(TaskDashboardNav,{});
  for(const href of ["/dashboard","/dashboard/tasks/posted","/dashboard/tasks/proposals"])assert.ok(html.includes(`href="${href}"`));
  assert.equal((html.match(/aria-current="page"/g)||[]).length,active?1:0);
  if(active)assert.ok(html.includes(`href="${active}" class="is-active" aria-current="page"`));
}
console.log("PASS: six dashboard navigation contexts, both routes always present, nested active state and prefix isolation (routing adapter, not browser acceptance).");

// Exercise PublicShell's real desktop/mobile branches with controlled session state.
// No Supabase calls or credentials; authentication and browser layout remain separate tests.
let shellSession=null,shellDrawer=false,shellState=0,shellRoles={status:"ready",publisher:true,solver:true};
Module._load=function(id,parent,isMain){
  if(id==="next/navigation")return {usePathname:()=>navPath,useRouter:()=>({push:noop,replace:noop,refresh:noop})};
  if(id==="next/link")return {__esModule:true,default:({href,children,...props})=>React.createElement("a",{href,...props},children)};
  if(id==="next/image")return {__esModule:true,default:({priority,unoptimized,...props})=>React.createElement("img",props)};
  if(id==="@/lib/auth")return {authConfigured:false,authSessionEvent:"auth-test"};
  if(id==="@/services/shared-navigation")return require(path.join(web,"src/services/shared-navigation.ts"));
  if(id==="@/components/account/use-workspace-navigation")return {useWorkspaceNavigation:()=>({links:require(path.join(web,"src/services/shared-navigation.ts")).eligibleWorkspaceLinks({sellerModes:[],publisher:shellRoles.status==="ready"&&shellRoles.publisher,solver:shellRoles.status==="ready"&&shellRoles.solver,organization:false}),loading:shellRoles.status==="loading",error:shellRoles.status==="error",retry:noop})};
  if(id==="@/services/forge-navigation-policy")return require(path.join(web,"src/services/forge-navigation-policy.ts"));
  if(id==="../donations/haven-navigation-state"&&parent.filename.endsWith("public-shell.tsx"))return {HavenNavigationContext:React.createContext(null),useHavenNavigationState:()=>({state:{status:"guest"},account:null,retry:noop})};
  if(id==="../donations/haven-entry-action"&&parent.filename.endsWith("public-shell.tsx"))return {HavenEntryAction:()=>null};
  if(id==="../tasks/forge-navigation-state"&&parent.filename.endsWith("public-shell.tsx"))return {ForgeNavigationContext:React.createContext(null),useForgeNavigationState:()=>({state:shellRoles,retry:noop})};
  if(id==="@/data/marketplace")return {localities:["DHA Phase 6"]};
  if(id==="@/services/notifications")return {setNotificationAccount:noop};
  if(id==="@/components/account/notification-bell")return {NotificationBell:()=>null};
  // Explicit TSX prevents Node's registered .css loader selecting the sibling stylesheet.
  if(id==="@/components/account/account-navigation")return loadModule.call(this,path.join(web,"src/components/account/account-navigation.tsx"),parent,isMain);
  if(id==="@/services/saved-items")return {savedItemsEvent:"saved-test"};
  if(id==="@/services/public-reuse-api")return {listSavedReuse:async()=>({items:[]})};
  if(id==="@/services/trove-commerce-api")return {getTroveCart:async()=>({items:[]}),listTroveSavedProducts:async()=>({items:[]}),troveCartEvent:"cart-test"};
  if(id==="@/services/reuse-commerce-api")return {getReuseCart:async()=>({items:[]})};
  if(id==="./search-bar"&&parent.filename.endsWith("public-shell.tsx"))return {SearchBar:()=>null};
  if(id==="react"&&parent.filename.endsWith("public-shell.tsx"))return {...React,useState:initial=>{
    const current=shellState++;return React.useState(current===0?shellDrawer:initial===null?shellSession:initial);
  }};
  if(id.startsWith("@/"))return loadModule.call(this,path.join(web,"src",id.slice(2)),parent,isMain);
  return loadModule.call(this,id,parent,isMain);
};
let PublicShell;
try{({PublicShell}=require(path.join(web,"src/components/public/public-shell.tsx")));}finally{Module._load=loadModule;}
let shellCases=0;
for(const pathname of ["/tasks","/tasks/browse","/tasks/task-1","/tasks/new","/tasks/task-1/propose","/dashboard/tasks/posted","/dashboard/tasks/proposals","/dashboard/tasks/posted/task-1/proposals","/dashboard/tasks/work/task-1","/new-products","/reuse","/donations","/dashboard","/tasks-other","/dashboard/tasks-other"])
for(const authenticated of [false,true])for(const drawer of [false,true])
for(const roles of [{status:"ready",publisher:false,solver:false},{status:"ready",publisher:true,solver:false},{status:"ready",publisher:false,solver:true},{status:"ready",publisher:true,solver:true},{status:"loading"},{status:"error"}]){
  shellRoles=roles;
  navPath=pathname;shellSession=authenticated?{email:"participant@example.invalid",fullName:"Participant"}:null;shellDrawer=drawer;shellState=0;
  const html=render(PublicShell,{children:React.createElement("div",null,"Page content")});
  const forge=pathname==="/tasks"||pathname.startsWith("/tasks/")||pathname==="/dashboard/tasks"||pathname.startsWith("/dashboard/tasks/");
  const visible=authenticated&&forge&&roles.status==="ready"&&(roles.publisher||roles.solver);
  assert.equal(html.includes('class="header-forge-dashboard"'),visible,`${pathname}: completed-role desktop boundary`);
  const workspaceGroups=[...html.matchAll(/<section class="account-navigation__group" aria-label="Your Workspaces">([\s\S]*?)<\/section>/g)];
  assert.equal(workspaceGroups.length,authenticated?(drawer?2:1):0,`${pathname}: shared workspace groups`);
  const expectedWorkspaceHrefs=authenticated&&roles.status==='ready'?require(path.join(web,"src/services/forge-navigation-policy.ts")).forgeStudioLinks(roles).map(e=>e[1]):[];
  for(const group of workspaceGroups)assert.deepEqual([...group[1].matchAll(/href="([^"]+)"/g)].map(m=>m[1]),expectedWorkspaceHrefs);
  if(visible){
    const entries=require(path.join(web,"src/services/forge-navigation-policy.ts")).forgeStudioLinks(roles);
    const desktop=html.match(/<nav aria-label="FORGE dashboards">([\s\S]*?)<\/nav>/)[1];
    assert.deepEqual([...desktop.matchAll(/href="([^"]+)"/g)].map(match=>match[1]),entries.map(entry=>entry[1]));
    assert.ok(html.includes("My Dashboard"));
  }else assert.ok(!html.includes("My Dashboard"));
  for(const href of ["/tasks/browse","/tasks/new","/dashboard/tasks/posted","/dashboard/tasks/proposals"])assert.ok(!(html.match(/<nav aria-label="FORGE dashboards">([\s\S]*?)<\/nav>/)?.[1]??"").includes(`href="${href}"`),`${pathname}: marketplace actions/leaf dashboards excluded from Studio dropdown`);
  shellCases++;
}
console.log(`PASS: ${shellCases} shared-navbar session/context/drawer render cases including FORGE, other marketplaces, guests and similar-prefix isolation. Controlled state, not signed-in/browser layout acceptance.`);

let studioSearch=new URLSearchParams();
Module._load=function(id,parent,isMain){
  if(id==="next/navigation")return {usePathname:()=>navPath,useSearchParams:()=>studioSearch};
  if(id==="next/link")return {__esModule:true,default:({href,children,...props})=>React.createElement("a",{href,...props},children)};
  if(id==="@/components/public/icons")return {Icon:()=>React.createElement("span",{"aria-hidden":true})};
  return loadModule.call(this,id,parent,isMain);
};
let ForgeWorkspace;
try{({ForgeWorkspace}=component("forge-workspace.tsx"));}finally{Module._load=loadModule;}
for(const [url,title] of [["/dashboard/tasks/publisher","Publisher Studio"],["/dashboard/tasks/solver","Solver Studio"],["/dashboard/tasks/solver/profile","Solver Studio"],["/dashboard/tasks/proposals?status=pending_confirmation","Solver Studio"],["/dashboard/tasks/posted?view=active","Publisher Studio"],["/dashboard/tasks/posted?status=completed","Publisher Studio"]]){
  const target=new URL(url,"http://localhost");navPath=target.pathname;studioSearch=target.searchParams;
  const html=render(ForgeWorkspace,{children:React.createElement("main",null,"Existing page content")});
  assert.ok(html.includes(title)&&html.includes("Existing page content"));
  assert.ok(html.includes('aria-controls="forge-navigation"')&&html.includes('aria-expanded="false"'));
  assert.equal((html.match(/aria-current="page"/g)||[]).length,1);
  assert.ok(!html.includes("<header"),"Studio frame must reuse the page's shared global navbar");
  assert.ok(html.includes("Switch studio")&&html.includes("FORGE marketplace"));
}
const textOnly=render(TaskFeedbackPanel,{reviews:[{id:"text",isOwn:false,status:"published",rating:null,comment:"Clear requirements",authorName:"Participant",createdAt:"2026-12-12T10:00:00Z"}],pendingReceivedCount:0});
assert.ok(textOnly.includes("Written feedback")&&textOnly.includes("Clear requirements")&&!textOnly.includes("null/5"));
console.log("PASS: six Studio/sidebar active/query contexts, mobile disclosure markup, no duplicate global navbar, and text-only published feedback rendering. Browser viewport acceptance remains separate.");

async function verifyDownloads() {
  const { saveExecutionDownload } = require(path.join(web, "src/services/execution-file-download.ts"));
  let appended = false, clicked = false, removed = false, revoked = false, savedName = "", delivered;
  const link = { set href(value) { assert.equal(value, "blob:test"); }, set download(value) { savedName = value; },
    click() { assert.ok(appended, "Anchor must belong to the document before click"); clicked = true; }, remove() { removed = true; } };
  global.document = { createElement: tag => { assert.equal(tag, "a"); return link; }, body: { appendChild: () => { appended = true; } } };
  const originalCreate = URL.createObjectURL, originalRevoke = URL.revokeObjectURL, originalTimer = global.setTimeout;
  URL.createObjectURL = blob => { delivered = blob; return "blob:test"; };
  URL.revokeObjectURL = value => { assert.equal(value, "blob:test"); revoked = true; };
  global.setTimeout = (callback, delay) => { assert.equal(delay, 30000); callback(); };
  try {
    await saveExecutionDownload(new Response("%PDF-original", { headers: { "Content-Type": "application/pdf" } }), "Original file.pdf");
    assert.ok(clicked && removed && revoked);
    assert.equal(savedName, "Original file.pdf"); assert.equal(delivered.type, "application/pdf"); assert.equal(await delivered.text(), "%PDF-original");
    for (const [status, body, message] of [[401, "", /Sign in again/], [403, "", /no longer have access/], [404, '{"title":"File removed"}', /File removed/], [503, '{"title":"Private file delivery is not configured"}', /not configured/], [503, "<html>gateway</html>", /unavailable/]]) {
      await assert.rejects(saveExecutionDownload(new Response(body, { status }), "file.pdf"), message);
    }
    await assert.rejects(saveExecutionDownload(new Response(""), "file.pdf"), /no downloadable content/);
    console.log("PASS: download filename/MIME/bytes/DOM cleanup and six authentication, storage-error and empty-response cases (mock DOM, not browser acceptance).");
  } finally {
    URL.createObjectURL = originalCreate; URL.revokeObjectURL = originalRevoke; global.setTimeout = originalTimer; delete global.document;
  }
}
verifyDownloads().catch(error => { console.error(error); process.exitCode = 1; });
