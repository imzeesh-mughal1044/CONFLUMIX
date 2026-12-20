import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  reactStrictMode: true,
  // Keep verification builds separate from the active development server and its cache.
  ...(process.env.CONFLUMIX_VERIFY_BUILD === "1" ? {
    distDir: ".tmp/geography-web-production",
    typescript: { tsconfigPath: ".tmp/geography-web-tsconfig.json" },
    webpack(config: Parameters<NonNullable<NextConfig["webpack"]>>[0]) { config.cache = false; return config; },
  } : {}),
};

export default nextConfig;
