type HeaderOptions = { production: boolean; httpsVerified: boolean; apiUrl?: string; supabaseUrl?: string };

export function nonceScriptPolicy(nonce: string, apiUrl?: string, supabaseUrl?: string) {
  if (!/^[A-Za-z0-9+/]{22,}={0,2}$/.test(nonce)) throw new Error("A fresh cryptographic CSP nonce is required.");
  const origins = new Set<string>();
  for (const value of [apiUrl, supabaseUrl]) {
    try { const url = new URL(value ?? ""); if (["http:","https:"].includes(url.protocol)) origins.add(url.origin); } catch { /* configuration validation is separate */ }
  }
  return [
    "default-src 'self'", `script-src 'self' 'nonce-${nonce}' 'strict-dynamic'`, "script-src-attr 'none'",
    // Existing React/Recharts positions, CSS variables and authored inline style
    // attributes require inline styles. This grants no inline script execution.
    "style-src 'self' 'unsafe-inline'", `img-src 'self' data: blob: ${[...origins].join(" ")} https://lh3.googleusercontent.com`.trim(),
    `connect-src 'self' ${[...origins].join(" ")}`.trim(), "font-src 'self' data:",
    `media-src 'self' blob: ${[...origins].join(" ")}`.trim(), "worker-src 'self' blob:",
    "frame-src 'none'", "object-src 'none'", "base-uri 'self'", "form-action 'self'", "frame-ancestors 'none'",
  ].join("; ");
}

export function browserSecurityHeaders({ production, httpsVerified }: HeaderOptions) {
  const headers = [
    { key: "X-Content-Type-Options", value: "nosniff" },
    { key: "X-Frame-Options", value: "DENY" },
    { key: "Referrer-Policy", value: "strict-origin-when-cross-origin" },
    { key: "Permissions-Policy", value: "camera=(), microphone=(), geolocation=(self)" },
    { key: "Cross-Origin-Opener-Policy", value: "same-origin-allow-popups" },
    // Baseline directives also cover static/non-document responses.
    { key: "Content-Security-Policy", value: "base-uri 'self'; object-src 'none'; frame-ancestors 'none'" },
  ];
  // Request-specific production script CSP is enforced by proxy.ts.
  // The Vercel production guard establishes an HTTPS-only edge configuration.
  // Local next start remains HTTP; no preload or unverified subdomain assertion.
  if (production && httpsVerified) headers.push({ key: "Strict-Transport-Security", value: "max-age=86400" });
  return headers;
}
