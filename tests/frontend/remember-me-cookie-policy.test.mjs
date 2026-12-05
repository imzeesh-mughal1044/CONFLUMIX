import test from "node:test";
import assert from "node:assert/strict";
import {
  REMEMBER_ME_MAX_AGE,
  browserCookies,
  clearRememberMePreference,
  getRememberMePreference,
  sessionCookieOptions,
  setBrowserAuthCookies,
  setRememberMePreference,
} from "../../apps/web/src/lib/supabase/session-persistence.ts";

test("Remember Me survives refresh while session mode and PKCE stay session scoped", () => {
  const jar = new Map();
  const writes = [];
  globalThis.location = { protocol: "https:" };
  globalThis.document = {
    get cookie() {
      return [...jar].map(([name, value]) => `${name}=${value}`).join("; ");
    },
    set cookie(header) {
      writes.push(header);
      const [pair] = header.split("; ");
      const [name, value] = pair.split("=");
      if (header.includes("Max-Age=0")) jar.delete(name);
      else jar.set(name, value);
    },
  };

  const auth = { name: "sb-test-auth-token.0", value: "base64-token", options: { path: "/", sameSite: "lax", maxAge: 34560000 } };
  const verifier = { name: "sb-test-auth-token-code-verifier", value: "verifier", options: auth.options };

  setRememberMePreference(true);
  setBrowserAuthCookies([auth, verifier]);
  assert.equal(getRememberMePreference(), true);
  assert.match(writes.at(-2), new RegExp(`Max-Age=${REMEMBER_ME_MAX_AGE}`));
  assert.doesNotMatch(writes.at(-1), /Max-Age|Expires/);
  assert.match(writes.at(-2), /Secure/);

  setBrowserAuthCookies([{ ...auth, value: "refreshed" }]);
  assert.match(writes.at(-2), new RegExp(`conflumix-remember-me=yes;.*Max-Age=${REMEMBER_ME_MAX_AGE}`));
  assert.match(writes.at(-1), new RegExp(`Max-Age=${REMEMBER_ME_MAX_AGE}`));

  setRememberMePreference(false);
  setBrowserAuthCookies([{ ...auth, value: "session-token" }]);
  assert.equal(getRememberMePreference(), false);
  assert.doesNotMatch(writes.at(-1), /Max-Age|Expires/);
  assert.equal(browserCookies().find(({ name }) => name === auth.name)?.value, "session-token");

  setBrowserAuthCookies([{ ...auth, value: "", options: { ...auth.options, maxAge: 0 } }]);
  assert.match(writes.at(-1), /Max-Age=0/);
  assert.equal(browserCookies().find(({ name }) => name === auth.name), undefined);
  clearRememberMePreference();
  assert.equal(browserCookies().find(({ name }) => name === "conflumix-remember-me"), undefined);

  assert.equal(sessionCookieOptions(auth, false).maxAge, undefined);
  assert.equal(sessionCookieOptions(auth, true).maxAge, REMEMBER_ME_MAX_AGE);
});
