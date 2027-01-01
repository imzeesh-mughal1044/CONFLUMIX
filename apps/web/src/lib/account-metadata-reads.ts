import { IdentityReadCoordinator } from "./identity-read-coordinator";
import { withRequestDeadline } from "./request-deadline";

const reads = new IdentityReadCoordinator();
const allowed = new Set(["/api/seller/marketplaces", "/api/seller/trove/store", "/api/seller/reuse/store", "/api/haven/organization/me", "/api/account/profile"]);

export function invalidateAccountMetadata() { reads.invalidate(); }

/** Only simultaneous reads; no completed-value TTL or cached authorization. */
export async function accountMetadataRead<T>(resource: string, account: string, load: (signal: AbortSignal) => Promise<T>, signal?: AbortSignal): Promise<T> {
  signal?.throwIfAborted();
  if (!allowed.has(resource)) throw new Error("Unsupported account metadata lookup.");
  // Never share a module-level pending request between server-rendered users.
  const bounded = () => withRequestDeadline(load, undefined, 20000, "Account information took too long to load. Retry shortly.");
  const value = typeof window === "undefined" ? bounded() : reads.run(`${account}:${resource}`, bounded);
  if (!signal) return structuredClone(await value);
  return new Promise<T>((resolve, reject) => {
    const abort = () => reject(signal.reason ?? new DOMException("Aborted", "AbortError"));
    signal.addEventListener("abort", abort, { once: true });
    value.then(result => {
      signal.removeEventListener("abort", abort);
      if (!signal.aborted) resolve(structuredClone(result));
    }, error => { signal.removeEventListener("abort", abort); reject(error); });
    if (signal.aborted) abort();
  });
}
