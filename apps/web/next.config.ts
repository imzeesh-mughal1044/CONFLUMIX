import type { NextConfig } from "next";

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
  reactStrictMode: true,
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
