import type { SupabaseClient } from "@supabase/supabase-js";

/** Owner SDK/RLS remains authoritative. No URL persistence or completed cache. */
export async function signedProductMedia(client: Pick<SupabaseClient,"storage">, paths: string[]): Promise<Map<string,string>> {
  const unique = [...new Set(paths)];
  if (unique.length > 1000 || unique.some(path => !path || path.length > 1024 || path.startsWith("/") || path.split("/").includes("..")))
    throw new Error("Saved media references exceed the supported bound.");
  const urls = new Map<string,string>();
  for (let offset = 0; offset < unique.length; offset += 100) {
    const batch = unique.slice(offset, offset + 100);
    const { data, error } = await client.storage.from("product-media").createSignedUrls(batch, 3600);
    if (error || !data) continue;
    for (const item of data) if (!item.error && item.path && batch.includes(item.path) && item.signedUrl)
      urls.set(item.path, item.signedUrl);
  }
  return urls;
}
