/** Bounded recovery for read-only reports, without retrying writes or authorization failures. */
export async function fetchAnalytics(url: string, init: RequestInit = {}): Promise<Response> {
  if ((init.method && init.method.toUpperCase() !== "GET") || init.body != null) {
    throw new Error("Analytics recovery supports GET requests only.");
  }
  const signal = init.signal
    ? AbortSignal.any([init.signal, AbortSignal.timeout(30000)])
    : AbortSignal.timeout(30000);
  for (let attempt = 0; ; attempt++) {
    signal.throwIfAborted();
    let delay = 1000 * (attempt + 1);
    try {
      const response = await fetch(url, { ...init, method: "GET", cache: "no-store", signal });
      if (attempt >= 2 || ![502, 503, 504].includes(response.status)) return response;
      const retryAfter = response.headers.get("Retry-After");
      if (retryAfter) {
        const seconds = Number(retryAfter);
        const requested = Number.isFinite(seconds) ? seconds * 1000 : Date.parse(retryAfter) - Date.now();
        if (requested > 10000) return response;
        if (Number.isFinite(requested)) delay = Math.max(delay, requested);
      }
      await response.body?.cancel();
    } catch (error) {
      if (signal.aborted || attempt >= 2 || !(error instanceof TypeError)) throw error;
    }
    await new Promise<void>((resolve, reject) => {
      const onAbort = () => { clearTimeout(timer); reject(signal.reason); };
      const timer = setTimeout(() => { signal.removeEventListener("abort", onAbort); resolve(); }, delay);
      signal.addEventListener("abort", onAbort, { once: true });
      if (signal.aborted) { signal.removeEventListener("abort", onAbort); onAbort(); }
    });
  }
}
