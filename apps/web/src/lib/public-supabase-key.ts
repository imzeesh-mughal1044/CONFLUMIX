/** Configuration classification only. Supabase still verifies actual API keys. */
export function assertPublicSupabaseKey(key: string) {
  if (/^sb_publishable_[A-Za-z0-9_-]{20,}$/.test(key)) return;
  // Legacy anon JWTs remain supported. Never treat a service-role JWT as public
  // merely because its name was placed in a NEXT_PUBLIC environment variable.
  if (key.length <= 4096) {
    const parts = key.split(".");
    if (parts.length === 3) {
      try {
        const payload = parts[1].replace(/-/g, "+").replace(/_/g, "/");
        const claims = JSON.parse(atob(payload.padEnd(Math.ceil(payload.length / 4) * 4, "=")));
        if (claims.role === "anon") return;
      } catch { /* Emit only the generic configuration error below. */ }
    }
  }
  throw new Error("Configure a Supabase publishable or legacy anon key in NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY. Server secrets and privileged keys are forbidden.");
}
