"use client";
import {confirmAction} from "@/components/system/feedback-provider";
import {LocationSelector} from "@/components/system/location-selector";
import {ThemeSelect} from "@/components/system/theme-select";
import { useEffect, useRef, useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import Link from "next/link";
import "./organization-profile.css";
import { OrganizationShell } from "./organization-shell";
import { deleteHavenDocument,downloadHavenDocument,emptyHavenProfile,getHavenOrganization,HavenApiError,saveHavenOrganization,uploadHavenDocument,type HavenOrganizationState,type HavenProfile } from "@/services/haven-organization";

const labels:Partial<Record<keyof HavenProfile,string>>={name:"Organization name",mission:"Mission",description:"Description and purpose",email:"Official email",phone:"Contact number",address:"Office address",city:"City",operationalArea:"Operational area",representative:"Authorized representative",designation:"Representative designation",whatsapp:"WhatsApp contact",registrationNumber:"Registration number (where applicable)",website:"Website",previousActivities:"Previous welfare activities"};
const required=new Set(["name","organizationType","mission","description","email","phone","address","city","operationalArea","representative","designation","beneficiaryGroups"]);

export function OrganizationProfile(){
  const router=useRouter(),[state,setState]=useState<HavenOrganizationState|null>(null),[profile,setProfile]=useState<HavenProfile>(emptyHavenProfile),[error,setError]=useState(""),[notice,setNotice]=useState(""),[busy,setBusy]=useState(false),[fields,setFields]=useState<Record<string,string[]>>({}),[kind,setKind]=useState("registration"),[file,setFile]=useState<File|null>(null),[reload,setReload]=useState(0);
  const errorRef=useRef<HTMLDivElement>(null),fileRef=useRef<HTMLInputElement>(null);
  useEffect(()=>{const abort=new AbortController();void getHavenOrganization(abort.signal).then(data=>{setState(data);setProfile(data.organization?.profile??{...emptyHavenProfile,email:data.defaults?.email??"",representative:data.defaults?.representative??"",phone:data.defaults?.phone??"",city:data.defaults?.city??""});setError("");setFields({});}).catch(e=>{if(abort.signal.aborted)return;if(e instanceof HavenApiError&&e.status===401){router.replace(`/auth/login?next=${encodeURIComponent("/dashboard/donations/profile")}`);return;}setError(e instanceof Error?e.message:"Organization unavailable.");});return()=>abort.abort();},[router,reload]);
  const restricted=state?.organization&&["suspended","rejected"].includes(state.organization.verificationStatus);
  const update=(key:keyof HavenProfile,value:string|number|null|string[])=>setProfile(p=>({...p,[key]:value}));
  function fail(e:unknown){setError(e instanceof Error?e.message:"The request failed.");setFields(e instanceof HavenApiError?e.fields??{}:{});setTimeout(()=>errorRef.current?.focus(),0);}
  async function save(event:FormEvent,complete:boolean){event.preventDefault();if(busy)return;setBusy(true);setError("");setNotice("");setFields({});try{const result=await saveHavenOrganization(profile,state?.organization?.version??0,complete);const next=await getHavenOrganization();setState(next);setProfile(next.organization!.profile);setNotice(complete?"Profile complete. Organization Studio is ready. Authenticity remains separate.":"Organization profile saved.");if(complete&&result.complete)router.push("/dashboard/donations");}catch(e){fail(e);}finally{setBusy(false);}}
  async function upload(){if(!file||busy)return;setBusy(true);setError("");try{await uploadHavenDocument(kind,file);const next=await getHavenOrganization();setState(next);setFile(null);if(fileRef.current)fileRef.current.value="";setNotice("Private supporting document saved.");}catch(e){fail(e);}finally{setBusy(false);}}
  function field(key:keyof HavenProfile,multiline=false,wide=false){
    const id=`haven-${key}`,isRequired=required.has(key);
    return <label className={multiline||wide?"haven-wide":""} key={key} htmlFor={id}>
      <span className="haven-profile-label">{labels[key]} {isRequired?<span className="haven-required" aria-label="required">*</span>:<small>Optional</small>}</span>
      {multiline?<textarea id={id} value={String(profile[key]??"")} onChange={e=>update(key,e.target.value)} rows={key==="mission"?3:5} maxLength={key==="mission"?1000:4000} aria-required={isRequired} aria-invalid={!!fields[key]} aria-describedby={fields[key]?`${id}-error`:undefined}/>:<input id={id} type={key==="email"?"email":key==="website"?"url":key==="phone"||key==="whatsapp"?"tel":"text"} value={String(profile[key]??"")} onChange={e=>update(key,e.target.value)} maxLength={key==="name"?160:key==="website"?1000:500} aria-required={isRequired} aria-invalid={!!fields[key]} aria-describedby={fields[key]?`${id}-error`:undefined}/>}
      {fields[key]&&<span className="field-error" id={`${id}-error`}>{fields[key].join(" ")}</span>}
    </label>;
  }
  const completed=state?.completeness?.completed??0,total=state?.completeness?.total??12;
  const complete=!!state?.organization?.completedAt;
  const sections=[["about","About the organization"],["contact","Contact & location"],["representative","Representative & beneficiaries"],["supporting","Additional information"],["documents","Private documents"]];
  return <OrganizationShell><div className="haven-profile-page">
    <header className="haven-profile-header">
      <div><p className="section-kicker">HAVEN / Organization Studio</p><h1>{state?.organization?"Organization profile":"Set up your organization"}</h1><p>Tell us about your organization and the communities you support. Required fields are marked *.</p></div>
      <span className="haven-profile-private"><ProfileGlyph kind="lock"/>Private workspace</span>
    </header>
    {error&&<div role="alert" tabIndex={-1} ref={errorRef} className="haven-message haven-profile-alert"><strong>We couldn’t save or load your profile</strong><p>{error}</p>{Object.keys(fields).length>0&&<ul>{Object.entries(fields).map(([key,values])=><li key={key}><a href={`#haven-${key}`}>{labels[key as keyof HavenProfile]??key}: {values.join(" ")}</a></li>)}</ul>}<button className="button button--secondary" type="button" onClick={()=>{setError("");setReload(n=>n+1);}}>Reload saved profile</button></div>}
    {notice&&<p role="status" className="haven-message haven-profile-success"><ProfileGlyph kind="check"/>{notice}</p>}
    {!state&&!error&&<div role="status" className="haven-profile-loading"><span/>Loading your organization profile…</div>}
    {state&&<>
      {restricted&&<p role="alert" className="haven-message">Organization access is restricted. Contact the platform administrator; completing a profile cannot remove a restriction.</p>}
      <div className="haven-profile-layout">
        <aside className="haven-profile-guide" aria-label="Profile setup guide">
          <section className="haven-profile-progress">
            <div className="haven-profile-progress-heading"><span className="haven-profile-icon"><ProfileGlyph kind="organization"/></span><span className={`haven-profile-status ${complete&&!restricted?"is-complete":""}`}>{restricted?"Restricted":complete?"Profile complete":"Draft profile"}</span></div>
            <h2>{complete?"Your profile is ready":"Build your profile"}</h2><p>Add the essentials to access Organization Studio.</p>
            <div className="haven-profile-progress-count"><strong>{completed}<span> / {total}</span></strong><span>required fields saved</span></div>
            <progress max={total} value={completed} aria-label="Saved required organization fields"/>
            <p className="haven-profile-progress-note">Based on your last save. Supporting documents are optional.</p>
            {!!state.completeness?.missing.length&&<details><summary>View remaining fields</summary><ul>{state.completeness.missing.map(key=><li key={key}>{labels[key as keyof HavenProfile]??(key==="organizationType"?"Organization type":"Beneficiary groups")}</li>)}</ul></details>}
          </section>
          <nav className="haven-profile-sections" aria-label="Profile sections"><p>ON THIS PAGE</p>{sections.map(([id,title],i)=><a key={id} href={`#haven-section-${id}`}><span>{String(i+1).padStart(2,"0")}</span>{title}</a>)}</nav>
          <div className="haven-profile-trust-note"><ProfileGlyph kind="lock"/><div><strong>Your information stays private</strong><p>Profile completeness measures information provided. It does not verify authenticity or legal charity status.</p></div></div>
        </aside>
        <div className="haven-profile-content">
          <form noValidate aria-label="Organization profile" onSubmit={event=>void save(event,true)}>
            <fieldset id="haven-section-about" className="haven-profile-card" disabled={busy||!!restricted}>
              <legend className="sr-only">Organization information</legend><ProfileSection number="01" title="About your organization" description="Start with the essentials: who you are and what you do."/>
              <div className="haven-form-grid">{field("name")}<label htmlFor="haven-organizationType"><span className="haven-profile-label">Organization type <span className="haven-required">*</span></span><ThemeSelect id="haven-organizationType" value={profile.organizationType} onChange={e=>update("organizationType",e.target.value)} aria-required="true" aria-invalid={!!fields.organizationType} aria-describedby={fields.organizationType?"haven-organizationType-error":undefined}><option value="">Select organization type</option>{[["ngo","NGO"],["non_profit","Non-profit"],["community_center","Community center"],["welfare_shelter","Welfare shelter"],["other","Other"]].map(([value,label])=><option key={value} value={value}>{label}</option>)}</ThemeSelect>{fields.organizationType&&<span id="haven-organizationType-error" className="field-error">{fields.organizationType.join(" ")}</span>}</label>{field("mission",true)}{field("description",true)}</div>
            </fieldset>
            <fieldset id="haven-section-contact" className="haven-profile-card" disabled={busy||!!restricted}>
              <legend className="sr-only">Contact and location</legend><ProfileSection number="02" title="Contact & location" description="How to reach your organization and where you operate."/>
              <div className="haven-form-grid">{field("email")}{field("phone")}{field("whatsapp")}{field("city")}<div><span>Geographic area (optional)</span><LocationSelector value={profile.locationId} disabled={busy} onApply={location=>setProfile(old=>({...old,locationId:location?.id??null,clearLocation:!location}))}/>{fields.locationId&&<p className="haven-field-error">{fields.locationId.join(" ")}</p>}</div>{field("address",false,true)}{field("operationalArea",false,true)}</div>
            </fieldset>
            <fieldset id="haven-section-representative" className="haven-profile-card" disabled={busy||!!restricted}>
              <legend className="sr-only">Representative and beneficiaries</legend><ProfileSection number="03" title="People behind your purpose" description="Identify your authorized representative and the groups you support."/>
              <div className="haven-form-grid">{field("representative")}{field("designation")}<label className="haven-wide" htmlFor="haven-beneficiaryGroups"><span className="haven-profile-label">Beneficiary groups <span className="haven-required">*</span></span><textarea id="haven-beneficiaryGroups" value={profile.beneficiaryGroups.join("\n")} onChange={e=>update("beneficiaryGroups",e.target.value.split("\n"))} rows={3} aria-required="true" aria-invalid={!!fields.beneficiaryGroups} aria-describedby={`haven-beneficiary-help${fields.beneficiaryGroups?" haven-beneficiaryGroups-error":""}`}/><small id="haven-beneficiary-help">One group per line, up to 20. Describe groups without identifying individual beneficiaries.</small>{fields.beneficiaryGroups&&<span id="haven-beneficiaryGroups-error" className="field-error">{fields.beneficiaryGroups.join(" ")}</span>}</label></div>
            </fieldset>
            <fieldset id="haven-section-supporting" className="haven-profile-card" disabled={busy||!!restricted}>
              <legend className="sr-only">Supporting information (optional)</legend><ProfileSection number="04" title="A little more about your work" description="Optional details that give your organization more context." optional/>
              <div className="haven-form-grid"><label htmlFor="haven-establishmentYear"><span className="haven-profile-label">Establishment year <small>Optional</small></span><input id="haven-establishmentYear" type="number" min={1800} max={new Date().getFullYear()} placeholder="e.g. 2015" value={profile.establishmentYear??""} onChange={e=>update("establishmentYear",e.target.value?Number(e.target.value):null)} aria-invalid={!!fields.establishmentYear} aria-describedby={fields.establishmentYear?"haven-establishmentYear-error":undefined}/>{fields.establishmentYear&&<span id="haven-establishmentYear-error" className="field-error">{fields.establishmentYear.join(" ")}</span>}</label>{field("registrationNumber")}{field("website",false,true)}<label className="haven-wide" htmlFor="haven-socialLinks"><span className="haven-profile-label">Social media links <small>Optional</small></span><input id="haven-socialLinks" value={profile.socialLinks.join(", ")} placeholder="https://…" onChange={e=>update("socialLinks",e.target.value.split(",").map(s=>s.trim()))} aria-invalid={!!fields.socialLinks} aria-describedby={`haven-social-help${fields.socialLinks?" haven-socialLinks-error":""}`}/><small id="haven-social-help">Up to ten HTTP(S) links, separated by commas.</small>{fields.socialLinks&&<span id="haven-socialLinks-error" className="field-error">{fields.socialLinks.join(" ")}</span>}</label>{field("previousActivities",true)}</div>
            </fieldset>
            <div className="haven-profile-savebar"><div><strong>{complete?"Keep your profile up to date":"Ready when you are"}</strong><p>{complete?"Save your changes before leaving this page.":"Save a draft or complete the required fields to open Studio."}</p></div><div className="haven-actions"><button className="button button--secondary" type="button" disabled={busy||!!restricted} onClick={event=>void save(event,false)}>Save {complete?"changes":"draft"}</button><button className="button button--primary" type="submit" disabled={busy||!!restricted}>{busy?"Saving…":complete?"Save and open Studio":"Complete profile and open Studio"}<ProfileGlyph kind="arrow"/></button></div></div>
          </form>
          <section id="haven-section-documents" className="haven-profile-card haven-profile-documents">
            <ProfileSection number="05" title="Private logo & supporting documents" description="Keep optional evidence together for future verification." optional/>
            <div className="haven-profile-document-notice"><ProfileGlyph kind="lock"/><p>Only your organization account can access these files. Uploading a document does not verify authenticity.</p></div>
            {!state.organization?<div className="haven-profile-upload-empty"><span className="haven-profile-icon"><ProfileGlyph kind="document"/></span><h3>A home for your supporting documents</h3><p>Save your organization draft to add a logo, registration evidence or examples of previous welfare activities.</p><a href="#haven-section-about">Start with your organization details <ProfileGlyph kind="arrow"/></a></div>:<>
              <div className="haven-profile-upload"><div className="haven-form-grid"><label htmlFor="haven-document-kind"><span className="haven-profile-label">Document purpose</span><ThemeSelect id="haven-document-kind" value={kind} onChange={e=>setKind(e.target.value)} disabled={busy||!!restricted}><option value="logo">Organization logo</option><option value="registration">Registration evidence</option><option value="activity_evidence">Previous welfare activity evidence</option><option value="other">Other supporting information</option></ThemeSelect></label><label htmlFor="haven-document-file"><span className="haven-profile-label">Choose file</span><input ref={fileRef} id="haven-document-file" type="file" accept={kind==="logo"?"image/png,image/jpeg,image/webp":"image/png,image/jpeg,image/webp,application/pdf"} disabled={busy||!!restricted} onChange={e=>setFile(e.target.files?.[0]??null)}/></label></div><div className="haven-profile-upload-footer"><p>PNG, JPG, WebP or PDF · Up to 5 MB each<br/>Images only for logos · Up to 20 documents</p><button type="button" className="button button--secondary" disabled={!file||busy||!!restricted} onClick={()=>void upload()}><ProfileGlyph kind="document"/>Upload privately</button></div></div>
              <ul className="haven-documents">{state.organization.documents.map(doc=><li key={doc.id}><span className="haven-profile-file-icon"><ProfileGlyph kind="document"/></span><div className="haven-profile-file-info"><strong>{doc.name}</strong><small>{doc.kind.replaceAll("_"," ")} · {(doc.byteSize/1024).toFixed(0)} KB</small></div><div className="haven-profile-file-actions"><button type="button" disabled={busy||!!restricted} onClick={()=>void downloadHavenDocument(doc).catch(fail)}>Download</button><button className="haven-profile-remove" type="button" disabled={busy||!!restricted} onClick={async ()=>{if(await confirmAction(`Remove access to ${doc.name}?`)){setBusy(true);void deleteHavenDocument(doc.id).then(()=>getHavenOrganization()).then(setState).catch(fail).finally(()=>setBusy(false));}}}>Remove</button></div></li>)}</ul>{state.organization.documents.length===0&&<p className="haven-profile-no-files">No documents yet. Add a file above whenever you’re ready.</p>}
            </>}
          </section>
          <Link className="haven-profile-back" href="/dashboard/donations">Back to Organization Studio</Link>
        </div>
      </div>
    </>}
  </div></OrganizationShell>;
}

function ProfileSection({number,title,description,optional=false}:{number:string;title:string;description:string;optional?:boolean}){
  return <div className="haven-profile-section-heading"><span className="haven-profile-section-number">{number}</span><div><h2>{title}{optional&&<span className="haven-profile-optional">Optional</span>}</h2><p>{description}</p></div></div>;
}
function ProfileGlyph({kind}:{kind:"organization"|"lock"|"document"|"check"|"arrow"}){
  return <svg aria-hidden="true" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round">{kind==="organization"?<><rect x="5" y="3" width="14" height="18" rx="2"/><path d="M9 7h1m4 0h1M9 11h1m4 0h1M10 21v-6h4v6"/></>:kind==="lock"?<><rect x="5" y="10" width="14" height="11" rx="2"/><path d="M8 10V7a4 4 0 0 1 8 0v3m-4 5v2"/></>:kind==="document"?<><path d="M14 3H6a1 1 0 0 0-1 1v16a1 1 0 0 0 1 1h12a1 1 0 0 0 1-1V8Z"/><path d="M14 3v5h5M9 12h6m-6 4h4"/></>:kind==="check"?<path d="m5 12 4 4L19 6"/>:<path d="M4 12h15m-6-6 6 6-6 6"/>}</svg>;
}
