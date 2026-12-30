const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const Module = require('node:module');
const ts = require('../../apps/web/node_modules/typescript');
function source(file) {
  const name = path.resolve('apps/web/src/lib', file + '.ts');
  const compiled = ts.transpileModule(fs.readFileSync(name, 'utf8'), { compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022 } }).outputText;
  const loaded = new Module(name, module); loaded.filename = name; loaded.paths = module.paths;
  loaded._compile(compiled, name); return loaded.exports;
}
const { validatePassword, PASSWORD_MIN_LENGTH } = source('validation');
const { PublicLocationCache } = source('public-location-cache');
const { browserSecurityHeaders } = source('security-headers');
const { assertPublicSupabaseKey } = source('public-supabase-key');
let checks = 0;
const check = (value, message) => { assert.ok(value, message); checks++; };
(async () => {
  check(PASSWORD_MIN_LENGTH === 8, 'Approved minimum is eight');
  const legacy = role => ['header', Buffer.from(JSON.stringify({role})).toString('base64url'), 'signature'].join('.');
  for (const value of ['sb_publishable_' + 'fixture'.repeat(5), legacy('anon')]) { assert.doesNotThrow(() => assertPublicSupabaseKey(value)); checks++; }
  for (const value of ['sb_secret_' + 'fixture'.repeat(5), legacy('service_role'), legacy('authenticated'), 'unknown-key']) { assert.throws(() => assertPublicSupabaseKey(value), /privileged keys are forbidden/); checks++; }
  for (const value of ['', '1234567', '😀😀😀😀']) check(Boolean(validatePassword(value)), 'Below eight Unicode characters rejected');
  for (const value of ['12345678', 'a b c d ', '😀😀😀😀😀😀😀😀', 'a'.repeat(64)]) check(validatePassword(value) === '', 'Eight or more characters accepted without arbitrary character classes');
  for (const value of ['a'.repeat(72), '😀'.repeat(18), 'é'.repeat(36)]) check(validatePassword(value) === '', 'Provider byte boundary is supported');
  for (const value of ['a'.repeat(73), '😀'.repeat(19), 'é'.repeat(37)]) check(Boolean(validatePassword(value)), 'Provider byte maximum is enforced without truncation');
  let now = 0, calls = 0;
  const cache = new PublicLocationCache(2, 100, () => now);
  let release;
  const load = () => { calls++; return new Promise(resolve => { release = resolve; }); };
  const abort = new AbortController();
  const first = cache.read('regions', load, abort.signal);
  const second = cache.read('regions', load);
  await Promise.resolve(); abort.abort();
  await assert.rejects(first, { name: 'AbortError' }); checks++;
  release({ items: ['region'] });
  const shared = await second; shared.items.push('consumer mutation');
  check(calls === 1, 'Simultaneous selectors share one network read');
  check((await cache.read('regions', load)).items.length === 1, 'Consumers cannot mutate cached reference data');
  now = 101;
  await cache.read('regions', async () => { calls++; return { items: [] }; });
  check(calls === 2, 'Expired entries fetch again');
  await cache.read('two', async () => 2);
  await cache.read('three', async () => 3);
  await cache.read('regions', async () => { calls++; return {}; });
  check(calls === 3, 'Capacity eviction is bounded');
  const broken = new PublicLocationCache(); let attempts = 0;
  for (let i = 0; i < 2; i++) { await assert.rejects(broken.read('failed', async () => { attempts++; throw Error('fixture failure'); })); checks++; }
  check(attempts === 2, 'Failures are never cached as success');
  cache.clear(); await cache.read('regions', async () => { calls++; return {}; });
  check(calls === 4, 'Explicit invalidation forces a fresh reference read');
  const local = Object.fromEntries(browserSecurityHeaders({ production: false, httpsVerified: false }).map(h => [h.key, h.value]));
  check(!local['Strict-Transport-Security'], 'Local development does not assert HTTPS');
  check(local['X-Frame-Options'] === 'DENY' && local['X-Content-Type-Options'] === 'nosniff', 'Framing and MIME controls are enforced');
  const production = Object.fromEntries(browserSecurityHeaders({ production: true, httpsVerified: true, apiUrl: 'https://api.example.invalid', supabaseUrl: 'https://auth.example.invalid' }).map(h => [h.key, h.value]));
  check(production['Strict-Transport-Security'] === 'max-age=86400', 'Only verified HTTPS opts into bounded HSTS');
  check(!production['Strict-Transport-Security'].includes('includeSubDomains'), 'No unsupported subdomain/preload assertion');
  check(production['Content-Security-Policy'].includes("frame-ancestors 'none'"), 'Compatible CSP subset is enforced');
  check(!production['Content-Security-Policy-Report-Only'], 'Static headers do not conflict with request-specific nonce enforcement');
  // Existing login remains separate from prospective signup/reset validation.
  const login = fs.readFileSync('apps/web/src/app/auth/login/page.tsx', 'utf8');
  check(!login.includes('validatePassword'), 'Legacy login has no signup minimum');
  console.log(`PASS: ${checks} password boundary, public-reference cache and header-policy assertions.`);
})().catch(error => { console.error(error.message); process.exitCode = 1; });
