const uuid = "[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}";
const publishedImage = new RegExp(`^/api/(?:trove/products|reuse/listings)/${uuid}/images/${uuid}$`, "i");

/** Only already-public, non-signed image proxies with existing max-age=60. */
export function canOptimizePublicMedia(source: string, apiBase = process.env.NEXT_PUBLIC_API_BASE_URL ?? ""): boolean {
  if (/^\/(?:brand|images)\//.test(source) && !/[?#]/.test(source)) return true;
  try {
    const base = new URL(apiBase);
    const image = new URL(source);
    return ["http:", "https:"].includes(image.protocol) && image.origin === base.origin &&
      !image.username && !image.password && !image.search && !image.hash && publishedImage.test(image.pathname);
  } catch { return false; }
}

export function publicMediaPatterns(apiBase: string | undefined) {
  try {
    const base = new URL(apiBase ?? "");
    if (!["http:", "https:"].includes(base.protocol) || base.username || base.password) return [];
    return ["/api/trove/products/*/images/*", "/api/reuse/listings/*/images/*"].map(pathname => ({
      protocol: base.protocol.slice(0, -1) as "https" | "http", hostname: base.hostname, port: base.port, pathname, search: "",
    }));
  } catch { return []; }
}
