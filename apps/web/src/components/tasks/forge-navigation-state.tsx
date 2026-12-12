"use client";

import { createContext, useContext, useEffect, useState } from "react";
import type { AuthSession } from "@/lib/auth";
import { forgeProfileChanged, getForgeProfile } from "@/services/forge-profile-api";
import { forgeProfileNavigation, type ForgeNavigationState } from "@/services/forge-navigation-policy";

const loading: ForgeNavigationState = { status: "loading" };
const guest: ForgeNavigationState = { status: "ready", publisher: false, solver: false };
type Navigation = { state: ForgeNavigationState; retry: () => void };
export const ForgeNavigationContext = createContext<Navigation>({ state: loading, retry: () => {} });
export const useForgeNavigation = () => useContext(ForgeNavigationContext);

// Reuses PublicShell's session. Nothing is persisted in browser storage or used as authorization.
export function useForgeNavigationState(session: AuthSession | null, authReady: boolean, enabled: boolean): Navigation {
  const [snapshot, setSnapshot] = useState<{ session: AuthSession; state: ForgeNavigationState } | null>(null);
  const [revision, setRevision] = useState(0);
  useEffect(() => {
    if (!enabled || !authReady || !session) return;
    let active = true;
    let controller: AbortController | undefined;
    const refresh = () => {
      controller?.abort();
      const request = new AbortController(); controller = request;
      setSnapshot({ session, state: loading });
      void getForgeProfile(request.signal).then(profile => {
        if (active && !request.signal.aborted) setSnapshot({ session, state: forgeProfileNavigation(profile) });
      }).catch(() => {
        if (active && !request.signal.aborted) setSnapshot({ session, state: { status: "error" } });
      });
    };
    queueMicrotask(() => { if (active) refresh(); });
    window.addEventListener(forgeProfileChanged, refresh);
    window.addEventListener("focus", refresh);
    return () => {
      active = false; controller?.abort();
      window.removeEventListener(forgeProfileChanged, refresh);
      window.removeEventListener("focus", refresh);
    };
  }, [session, authReady, enabled, revision]);
  // Session object identity prevents a previous account/login snapshot being shown on a new session.
  const state = !authReady ? loading : !session ? guest : snapshot?.session === session ? snapshot.state : loading;
  return { state, retry: () => setRevision(value => value + 1) };
}
