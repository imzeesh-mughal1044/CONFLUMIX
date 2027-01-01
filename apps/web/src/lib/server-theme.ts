import "server-only";
import {cookies} from "next/headers";
import {createSupabaseServerClient} from "./supabase/server";
import {supabaseConfigured} from "./supabase/config";
import {GUEST_THEME_COOKIE, themePreference, type ThemePreference} from "./theme";

/** Fetch before rendering so a returning account never paints another account's theme. */
export async function readServerTheme(): Promise<{preference: ThemePreference; accountId: string | null}> {
  const cookieStore = await cookies();
  const guest = {preference: themePreference(cookieStore.get(GUEST_THEME_COOKIE)?.value), accountId: null};
  const fallback = {preference: "light" as const, accountId: null};
  const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "");
  if (!supabaseConfigured) return guest;
  try {
    const client = await createSupabaseServerClient();
    const {data} = await client.auth.getSession();
    if (!data.session) return guest;
    if (!base) return {preference: "light", accountId: data.session.user.id};
    const response = await fetch(`${base}/api/account/profile/appearance`, {cache: "no-store", headers: {Authorization: `Bearer ${data.session.access_token}`}, signal: AbortSignal.timeout(4000)});
    return {preference: response.ok ? themePreference((await response.json()).themePreference) : "light", accountId: data.session.user.id};
  } catch {return fallback;}
}
