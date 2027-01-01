import type { NextConfig } from "next";
import { browserSecurityHeaders } from "./src/lib/security-headers";
import { assertPublicSupabaseKey } from "./src/lib/public-supabase-key";
import { publicMediaPatterns } from "./src/lib/public-media-optimization";

const configuredPublicKey = process.env.NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY;
if (configuredPublicKey) assertPublicSupabaseKey(configuredPublicKey);

if (process.env.VERCEL === "1") {
  for (const name of ["NEXT_PUBLIC_API_BASE_URL", "NEXT_PUBLIC_SUPABASE_URL"]) {
    const value = process.env[name];
    const url = value ? new URL(value) : null;
    if (!url || url.protocol !== "https:" || ["localhost", "127.0.0.1", "[::1]"].includes(url.hostname)) {
      throw new Error(`${name} must be a deployed HTTPS URL on Vercel.`);
    }
  }
  const key = process.env.NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY;
  if (!key || key.startsWith("sb_secret_")) throw new Error("Configure the public Supabase publishable key only.");
}

const nextConfig: NextConfig = {
  // Development request URLs/action arguments/browser forwarding can contain credentials or private data.
  logging: { incomingRequests: false, serverFunctions: false, browserToTerminal: false },
  reactStrictMode: true,
  poweredByHeader: false,
  images: {
    remotePatterns: publicMediaPatterns(process.env.NEXT_PUBLIC_API_BASE_URL),
    minimumCacheTTL: 60,
    maximumRedirects: 0,
    maximumResponseBody: 6 * 1024 * 1024,
    qualities: [75],
    formats: ["image/webp"],
    // Remote patterns remain exact even in this explicitly local environment.
    dangerouslyAllowLocalIP: process.env.VERCEL !== "1" &&
      (process.env.NODE_ENV === "development" || process.env.CONFLUMIX_VERIFY_BUILD === "1") &&
      /^https?:\/\/(?:localhost|127\.0\.0\.1)(?::\d+)?(?:\/|$)/.test(process.env.NEXT_PUBLIC_API_BASE_URL ?? ""),
  },
  // Laboratory transport only: lets a port-3100 verification build exercise
  // real content through its own origin without changing the API CORS policy,
  // copying credentials, or starting a second database-connected API process.
  ...(process.env.CONFLUMIX_VERIFY_BUILD === "1" && process.env.CONFLUMIX_VERIFY_API_PROXY === "1" && process.env.VERCEL !== "1" ? {
    async rewrites() {
      return [{ source: "/api/:path*", destination: "http://localhost:5000/api/:path*" }];
    },
  } : {}),
  async headers() {
    return [{ source: "/:path*", headers: browserSecurityHeaders({
      production: process.env.NODE_ENV === "production",
      httpsVerified: process.env.VERCEL === "1",
      apiUrl: process.env.NEXT_PUBLIC_API_BASE_URL,
      supabaseUrl: process.env.NEXT_PUBLIC_SUPABASE_URL,
    }) }];
  },
  // Keep optional Node-only ZIP/S3 adapters out of server bundles. Browser builds
  // still use ExcelJS's browser entry; spreadsheets never use its S3 adapter.
  serverExternalPackages: ["exceljs"],
  // Keep verification builds separate from the active development server and its cache.
  ...(process.env.CONFLUMIX_VERIFY_BUILD === "1" ? {
    distDir: ".tmp/geography-web-production",
    typescript: { tsconfigPath: ".tmp/geography-web-tsconfig.json" },
    webpack(config: Parameters<NonNullable<NextConfig["webpack"]>>[0]) { config.cache = false; return config; },
  } : {}),
};

export default nextConfig;
