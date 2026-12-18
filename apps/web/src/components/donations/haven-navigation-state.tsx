"use client";

import { createContext, useContext, useEffect, useState } from "react";
import type { AuthSession } from "@/lib/auth";
import { getHavenOrganization, havenProfileChanged } from "@/services/haven-organization";
import type { HavenNavigationState } from "@/services/haven-navigation-policy";

type Navigation = { state: HavenNavigationState; account: string | null; retry: () => void };
export const HavenNavigationContext = createContext<Navigation>({ state: { status: "loading" }, account: null, retry: () => {} });
export const useHavenNavigation = () => useContext(HavenNavigationContext);

// One server-backed snapshot per shell session, shared by entry actions and workspace content.
// Never persist eligibility in localStorage. Old requests cannot restore another account's state.
export function useHavenNavigationState(session: AuthSession | null, authReady: boolean): Navigation {
  const [snapshot, setSnapshot] = useState<{ session: AuthSession; state: HavenNavigationState } | null>(null);
  const [revision, setRevision] = useState(0);
  useEffect(() => {
    if (!authReady || !session) return;
    let active = true;
    let controller: AbortController | undefined;
    const refresh = () => {
      controller?.abort();
      const request = new AbortController(); controller = request;
      setSnapshot(previous => previous?.session === session ? previous : { session, state: { status: "loading" } });
      void getHavenOrganization(request.signal).then(profile => {
        if (active && !request.signal.aborted) setSnapshot({ session, state: { status: "ready", profile } });
      }).catch(() => {
        if (active && !request.signal.aborted) setSnapshot({ session, state: { status: "error" } });
      });
    };
    queueMicrotask(() => { if (active) refresh(); });
    window.addEventListener(havenProfileChanged, refresh);
    window.addEventListener("focus", refresh);
    return () => {
      active = false; controller?.abort();
      window.removeEventListener(havenProfileChanged, refresh);
      window.removeEventListener("focus", refresh);
    };
  }, [session, authReady, revision]);
  const state: HavenNavigationState = !authReady ? { status: "loading" } : !session ? { status: "guest" }
    : snapshot?.session === session ? snapshot.state : { status: "loading" };
  return { state, account: session?.email ?? null, retry: () => setRevision(value => value + 1) };
}
