const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { createRequire } = require('node:module');
const ts = createRequire(path.resolve('apps/web/package.json'))('typescript');
const code = ts.transpileModule(fs.readFileSync('apps/web/next.config.ts', 'utf8'), { compilerOptions: { module: ts.ModuleKind.CommonJS } }).outputText;
const names = ['VERCEL', 'NEXT_PUBLIC_API_BASE_URL', 'NEXT_PUBLIC_SUPABASE_URL', 'NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY'];
const original = Object.fromEntries(names.map(name => [name, process.env[name]]));
function config() { const module = { exports: {} }; new Function('module', 'exports', code)(module, module.exports); return module.exports.default; }
try {
  names.forEach(name => delete process.env[name]);
  assert.ok(config()); // Local development keeps its established configuration.
  process.env.VERCEL = '1';
  assert.throws(config, /NEXT_PUBLIC_API_BASE_URL/);
  process.env.NEXT_PUBLIC_API_BASE_URL = 'http://localhost:5000';
  assert.throws(config, /NEXT_PUBLIC_API_BASE_URL/);
  process.env.NEXT_PUBLIC_API_BASE_URL = 'https://api.example.invalid';
  assert.throws(config, /NEXT_PUBLIC_SUPABASE_URL/);
  process.env.NEXT_PUBLIC_SUPABASE_URL = 'https://project.supabase.co';
  assert.throws(config, /publishable key/);
  process.env.NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY = 'sb_secret_test_only';
  assert.throws(config, /publishable key/);
  process.env.NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY = 'sb_publishable_test_only';
  assert.ok(config());
  console.log('PASS 7 frontend deployment environment assertions; no network or secret output.');
} finally { names.forEach(name => { if (original[name] === undefined) delete process.env[name]; else process.env[name] = original[name]; }); }
