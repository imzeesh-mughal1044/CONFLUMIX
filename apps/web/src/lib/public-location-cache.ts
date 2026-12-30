/** Bounded already-public reference data only. Never identity or business state.
 * Historical class name retained for existing geographic consumers.
 */
export class PublicLocationCache {
  private entries = new Map<string, { value: Promise<unknown>; expires: number; pending: boolean }>();
  private active = 0;

  constructor(private readonly capacity = 128, private readonly ttl = 15 * 60_000, private readonly now = Date.now) {}

  clear() { this.entries.clear(); }

  async read<T>(key: string, load: () => Promise<T>, signal?: AbortSignal): Promise<T> {
    signal?.throwIfAborted();
    let entry = this.entries.get(key);
    if (entry && !entry.pending && entry.expires <= this.now()) {
      this.entries.delete(key); entry = undefined;
    }
    if (!entry) {
      if (this.active >= 16) throw new Error("Too many location lookups. Please retry shortly.");
      while (this.entries.size >= this.capacity) {
        const oldest = [...this.entries].find(([, value]) => !value.pending);
        if (!oldest) throw new Error("Location lookups are busy. Please retry shortly.");
        this.entries.delete(oldest[0]);
      }
      this.active++;
      const current = { value: Promise.resolve() as Promise<unknown>, expires: Infinity, pending: true };
      current.value = Promise.resolve().then(load).then(value => {
        current.pending = false;
        current.expires = this.now() + this.ttl;
        return value;
      }).catch(error => {
        if (this.entries.get(key) === current) this.entries.delete(key);
        throw error;
      }).finally(() => { this.active--; });
      entry = current;
      this.entries.set(key, current);
    } else {
      // Touch for bounded least-recently-used eviction.
      this.entries.delete(key); this.entries.set(key, entry);
    }
    const shared = entry.value;
    // One unmounted selector must not cancel a request another selector needs.
    if (!signal) return structuredClone(await shared) as T;
    return new Promise<T>((resolve, reject) => {
      const aborted = () => reject(signal.reason ?? new DOMException("Aborted", "AbortError"));
      signal.addEventListener("abort", aborted, { once: true });
      shared.then(value => {
        signal.removeEventListener("abort", aborted);
        if (!signal.aborted) resolve(structuredClone(value) as T);
      }, error => {
        signal.removeEventListener("abort", aborted); reject(error);
      });
      if (signal.aborted) aborted();
    });
  }
}
