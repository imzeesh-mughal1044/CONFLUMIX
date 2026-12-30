/** In-flight deduplication only: never a TTL cache of authorization decisions. */
export class IdentityReadCoordinator {
  private generation = 0;
  private pending = new Map<string, Promise<unknown>>();
  constructor(private readonly maximumPending = 32) {}

  invalidate() {
    this.generation++;
    this.pending.clear();
  }

  run<T>(operation: string, load: () => Promise<T>, commit: (value: T) => void = () => {}): Promise<T> {
    const current = this.pending.get(operation);
    if (current) return current as Promise<T>;
    if (this.pending.size >= this.maximumPending) return Promise.reject(new Error("Account information is busy. Retry shortly."));
    const generation = this.generation;
    const promise = Promise.resolve().then(load).then(value => {
      if (generation !== this.generation) throw new Error("Your account changed. Reload this page.");
      commit(value);
      return value;
    }).finally(() => {
      if (this.pending.get(operation) === promise) this.pending.delete(operation);
    });
    this.pending.set(operation, promise);
    return promise;
  }
}
