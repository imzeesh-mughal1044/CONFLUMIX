"use client";

import Image from "next/image";
import type { AuthChangeEvent, Session } from "@supabase/supabase-js";
import { useEffect, useState, type ReactNode } from "react";
import { authConfigured, authSessionEvent, getAuthClient, readAuthSession } from "@/lib/auth";
import { accountChanged } from "@/services/account-api";
import { getProfilePhoto, getUserProfile } from "@/services/account-profile";
import { forgePhotoUrl, getForgeProfile } from "@/services/forge-profile-api";
import { getHavenOrganization, havenProfileChanged } from "@/services/haven-organization";

function IdentityImage({ source, initials }: { source: string; initials: string }) {
  const [failed, setFailed] = useState(false);
  return source && !failed
    ? <Image src={source} alt="" width={44} height={44} unoptimized onError={() => setFailed(true)}/>
    : <span className="workspace-identity__initials" aria-hidden="true">{initials}</span>;
}

export function WorkspaceIdentity({ designation, name, image = "", inline = false, children }: {
  designation: string; name: string; image?: string; inline?: boolean; children?: ReactNode;
}) {
  const initials = name.trim().split(/\s+/).slice(0, 2).map(word => Array.from(word)[0]).join("").toUpperCase() || "…";
  return <div className={`workspace-identity ${inline ? "workspace-identity--inline" : "seller-sidebar__identity"}`}>
    <p className="workspace-identity__designation">{designation}</p>
    <div className="workspace-identity__row">
      <div className="workspace-identity__image"><IdentityImage key={image} source={image} initials={initials}/></div>
      <strong className="workspace-identity__name">{name}</strong>
    </div>
    {children}
  </div>;
}

// Uses only existing owner-scoped profile/photo APIs. No branding or business writes.
export function AccountWorkspaceIdentity({ designation, forge = false, organization = false, inline = false, children }: {
  designation: string; forge?: boolean; organization?: boolean; inline?: boolean; children?: ReactNode;
}) {
  const [identity, setIdentity] = useState<{ name: string; image: string } | null>(null);
  useEffect(() => {
    let active = true, sequence = 0, ownedUrl = "", accountEmail: string | null = null;
    let timer: ReturnType<typeof setTimeout> | undefined;
    const dispose = (url: string) => { if (url) URL.revokeObjectURL(url); };
    const load = async () => {
      const current = ++sequence;
      setIdentity(null);
      dispose(ownedUrl); ownedUrl = "";
      let image = "";
      try {
        const session = await readAuthSession();
        if (!session || !active || current !== sequence) return;
        accountEmail = session.email.toLowerCase();
        if (organization) {
          const own = await getHavenOrganization();
          const latest = await readAuthSession();
          if (active && current === sequence && latest?.email === session.email)
            setIdentity({ name: own.organization?.profile.name || "Your organization", image: "" });
          return;
        }
        // Keep the verified account name usable while its optional profile/photo
        // read is pending or unavailable; authorization still belongs to the API.
        setIdentity({ name: session.fullName, image: "" });
        const profile = forge ? await getForgeProfile() : await getUserProfile();
        if (!active || current !== sequence || profile.email.toLowerCase() !== session.email.toLowerCase()) return;
        const name = ("displayName" in profile ? profile.displayName : profile.fullName) || profile.fullName || session.fullName;
        if (profile.hasPhoto) {
          try { image = forge && profile.accountId ? await forgePhotoUrl(profile.accountId) : await getProfilePhoto(); }
          catch { /* An unavailable photo falls back to the verified profile's initials. */ }
        }
        const latest = await readAuthSession();
        if (!active || current !== sequence || latest?.email !== session.email) { dispose(image); return; }
        ownedUrl = image;
        setIdentity({ name, image });
      } catch { dispose(image); }
    };
    const refresh = () => {
      clearTimeout(timer);
      timer = setTimeout(() => { if (active) void load(); }, 0);
    };
    refresh();
    // Clear identity immediately on sign-out/account replacement. Defer network
    // work until outside Supabase's synchronous auth callback/lock.
    const auth = authConfigured ? getAuthClient().auth.onAuthStateChange((event: AuthChangeEvent, session: Session | null) => {
      const email = session?.user.email?.toLowerCase() ?? null;
      if (event === "SIGNED_OUT" || email !== accountEmail || event === "USER_UPDATED") {
        sequence++; setIdentity(null); dispose(ownedUrl); ownedUrl = "";
        accountEmail = email;
        if (email) refresh(); else clearTimeout(timer);
      }
    }) : null;
    const events = [authSessionEvent, accountChanged, "conflumix-forge-profile-changed", havenProfileChanged];
    events.forEach(event => window.addEventListener(event, refresh));
    return () => { active = false; sequence++; clearTimeout(timer); auth?.data.subscription.unsubscribe(); dispose(ownedUrl); events.forEach(event => window.removeEventListener(event, refresh)); };
  }, [forge, organization]);
  return <WorkspaceIdentity designation={designation} name={identity?.name || (organization ? "Your organization" : "Your workspace")} image={identity?.image} inline={inline}>{children}</WorkspaceIdentity>;
}
