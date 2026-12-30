import { PublicLocationCache } from "@/lib/public-location-cache";

const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";
const referenceData = new PublicLocationCache(8, 15 * 60_000);

/** Exact standard-reference allowlist: no seller/custom definitions or tasks. */
export async function forgeReferenceData<T>(kind: "categories" | "skills"): Promise<T> {
  if (!base) throw new Error("Task reference data is not configured.");
  if (kind !== "categories" && kind !== "skills") throw new Error("Unsupported reference lookup.");
  const url = `${base}/api/tasks/${kind}`;
  return referenceData.read(url, async () => {
    const response = await fetch(url, { cache: "no-store", signal: AbortSignal.timeout(20_000), headers: { Accept: "application/json" } });
    if (!response.ok) throw new Error("Task reference data is temporarily unavailable. Try again.");
    const reader = response.body?.getReader();
    if (!reader) throw new Error("Task reference data is unavailable.");
    const chunks: Uint8Array[] = [];
    let size = 0;
    try {
      while (true) {
        const { value, done } = await reader.read();
        if (done) break;
        size += value.byteLength;
        if (size > 512 * 1024 || chunks.length >= 4096) {
          await reader.cancel();
          throw new Error("Task reference data exceeded its safe response limit.");
        }
        chunks.push(value);
      }
    } finally { reader.releaseLock(); }
    const bytes = new Uint8Array(size);
    let offset = 0;
    for (const chunk of chunks) { bytes.set(chunk, offset); offset += chunk.byteLength; }
    return JSON.parse(new TextDecoder().decode(bytes)) as T;
  });
}
