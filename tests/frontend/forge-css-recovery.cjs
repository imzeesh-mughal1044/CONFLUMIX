// Verify the recovered authored rules and their inclusion in production CSS.
// This checks stylesheet contracts, not authenticated visual acceptance.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../..');
const web = path.join(root, 'apps/web');
const installed = require('node:module').createRequire(path.join(web, 'package.json'));
const postcss = installed('postcss');
const publicCss = fs.readFileSync(path.join(web, 'src/app/public.css'), 'utf8');
const forgeCss = fs.readFileSync(path.join(web, 'src/app/forge.css'), 'utf8');
const layout = fs.readFileSync(path.join(web, 'src/app/layout.tsx'), 'utf8');
for (const file of ['globals.css', 'public.css', 'forge.css']) assert.ok(layout.includes(`import "./${file}"`));
const css = postcss.parse(publicCss + '\n' + forgeCss);
function rule(selector, declarations, media) {
  let found = false;
  css.walkRules(node => {
    if (!node.selectors.includes(selector)) return;
    if (media && (node.parent.type !== 'atrule' || node.parent.params.replaceAll(' ', '') !== media)) return;
    // Theme tokens preserve the exact approved Light fallback, including #fff.
    const values = Object.fromEntries(node.nodes.filter(n => n.type === 'decl').map(n => [n.prop, n.value.replace(/var\(--theme-[\w-]+,([^()]+)\)/g, '$1')]));
    if (Object.entries(declarations).every(([key, value]) => values[key] === value)) found = true;
  });
  assert.ok(found, `Missing approved rule: ${selector} ${media || ''}`);
}
rule('.header-forge-dashboard', { position: 'relative' });
rule('.header-forge-dashboard summary', { display: 'flex', 'list-style': 'none', 'min-height': '44px' });
rule('.header-forge-dashboard summary::-webkit-details-marker', { display: 'none' });
rule('.header-forge-dashboard summary svg', { transform: 'rotate(90deg)' });
rule('.header-forge-dashboard[open] summary svg', { transform: 'rotate(-90deg)' });
rule('.header-forge-dashboard nav', { position: 'absolute', right: '0', width: '230px' });
rule('.header-forge-dashboard nav a.is-active', { background: 'var(--surface-selected)', color: 'var(--primary-soft-fg)' });
rule('.header-forge-dashboard :focus-visible', { 'outline-offset': '2px' });
rule('.mobile-forge-dashboard', { padding: '10px 12px' });
rule('.mobile-forge-dashboard a.is-active', { background: 'var(--surface-selected)' });
rule('.header-forge-dashboard', { display: 'none' }, '(max-width:1100px)');
rule('.public-app[data-forge-nav="true"] .menu-toggle', { display: 'grid' }, '(max-width:1280px)');
rule('.forge-studio', { 'max-width': '1240px' });
rule('.forge-studio-metrics', { display: 'grid', 'grid-template-columns': 'repeat(3,minmax(0,1fr))' });
rule('.forge-profile fieldset', { display: 'grid', gap: '16px' });
rule('.forge-profile label', { display: 'grid', gap: '8px' });
rule('.forge-profile input', { border: '1px solid var(--control-border)' });
rule('.forge-profile textarea', { 'min-height': '100px' });
rule('.forge-profile-photo', { width: '88px', height: '88px', 'object-fit': 'cover' });
rule('.forge-profile-choices label', { display: 'flex', 'min-height': '44px' });
rule('.forge-profile-choices', { 'grid-template-columns': '1fr' }, '(max-width:700px)');
rule('.forge-price-actions', { display: 'flex', 'flex-wrap': 'wrap' });
rule('.account-reviews-page .forge-feedback-list article', { padding: '20px' });
rule('.execution-files input[type="checkbox"]', { width: '18px', height: '18px' });
rule('.execution-files input[type="file"]', { 'min-height': '0', 'max-width': '100%' });
console.log('PASS: 25 recovered/preserved stylesheet contracts, root imports and responsive rules.');
if (process.argv[2]) {
  const dir = path.resolve(process.argv[2]);
  const files = fs.readdirSync(dir, { recursive: true }).filter(file => file.endsWith('.css'));
  assert.ok(files.length, 'Production CSS must exist');
  const generated = files.map(file => fs.readFileSync(path.join(dir, file), 'utf8')).join('\n');
  const classes = new Set();
  css.walkRules(node => {
    for (const match of node.selector.matchAll(/\.(?:forge|task|proposal|workroom|execution|submission|history|header-forge|mobile-forge)[\w-]*/g)) classes.add(match[0]);
  });
  for (const name of classes) assert.ok(generated.includes(name), `Production CSS omits ${name}`);
  console.log(`PASS: ${classes.size} FORGE class selectors retained in ${files.length} production CSS assets.`);
}
