// Controlled fixtures only; no credentials, live reviews or database writes.
const assert = require('node:assert/strict'), fs = require('node:fs'), path = require('node:path'), vm = require('node:vm');
const Module = require('node:module'), root = path.resolve(__dirname, '../..'), web = path.join(root, 'apps/web');
const installed = Module.createRequire(path.join(web, 'package.json'));
const ts = installed('typescript'), React = installed('react'), {renderToStaticMarkup: render} = installed('react-dom/server');
for (const extension of ['.ts','.tsx']) require.extensions[extension] = (module, filename) => module._compile(ts.transpileModule(fs.readFileSync(filename,'utf8'), {compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX},fileName:filename}).outputText, filename);
const {themePreference, resolveTheme, themeBootstrap, guestTheme} = require(path.join(web,'src/lib/theme.ts'));
const {RatingStars, StarRatingInput, RatingOverview} = require(path.join(web,'src/components/system/star-rating.tsx'));
let checks = 0;
function check(condition, label) {assert.ok(condition,label); checks++;}
for (const preference of ['light','dark','system']) for (const systemDark of [false,true]) {
  const document = {documentElement:{dataset:{}}}, expected = preference === 'system' ? (systemDark ? 'dark' : 'light') : preference;
  vm.runInNewContext(themeBootstrap(preference), {document,matchMedia:()=>({matches:systemDark})});
  check(document.documentElement.dataset.theme === expected, `Pre-paint ${preference}/${systemDark}`);
  check(resolveTheme(preference,systemDark) === expected, `Live resolution ${preference}/${systemDark}`);
}
for (const invalid of [null,undefined,'','auto','Dark','</script><script>alert(1)</script>']) {
  check(themePreference(invalid) === 'light','Unknown preference defaults to Light');
  check(!themeBootstrap(invalid).includes('<'), 'Bootstrap allowlists interpolated preference');
}
check(guestTheme('other=value; conflumix-guest-appearance=dark; another=value') === 'dark','Guest cookie reads only the appearance key');
check(guestTheme('conflumix-guest-appearance=auto') === 'light','Invalid guest storage defaults to Light');
check(guestTheme('') === 'light','New guest defaults to Light');
for (const value of [1,2,3,4,5]) {
  const html = render(React.createElement(StarRatingInput,{value,onChange:()=>{},required:true}));
  check((html.match(/type="radio"/g)||[]).length === 5,'Five native keyboard/touch radio controls');
  check((html.match(/checked=""/g)||[]).length === 1,'Exactly one selected rating');
  check((html.match(/<input[^>]*checked=""[^>]*>/g)||[]).some(input=>input.includes(`value="${value}"`)),'Persisted integer selection represented');
  check(html.includes(['Poor','Fair','Good','Very Good','Excellent'][value-1]),'Description present');
  check(!html.includes('Clear rating'),'Required completion rating cannot be cleared');
}
const emptyInput = render(React.createElement(StarRatingInput,{value:0,onChange:()=>{}}));
check(!emptyInput.includes('checked=""'),'Optional written-only review has no fabricated stars');
const fractional = render(React.createElement(RatingStars,{value:3.25,count:4}));
check(fractional.includes('width:25%'),'Fractional average retains actual partial fill');
check(fractional.includes('3.3 out of 5 stars from 4 ratings'),'Average and count have an accessible label');
for (const value of [null,NaN]) {const empty = render(React.createElement(RatingStars,{value})); check(empty.includes('No reviews yet') && empty.includes('☆☆☆☆☆'),'Missing average has five empty stars');}
const overview = render(React.createElement(RatingOverview,{data:{averageRating:3.25,ratingCount:4,reviewCount:5,ratingDistribution:[{label:'1',value:1},{label:'3',value:1},{label:'4',value:1},{label:'5',value:1}]}}));
check(overview.includes('5 published reviews · 4 star ratings'),'Written-only reviews counted separately');
check((overview.match(/<meter /g)||[]).length === 5,'All five distribution bars present');
check(overview.includes('2 star reviews: 0'),'Zero star bucket is explicit');
check(overview.includes('max="4"'),'Distribution uses rated-review denominator');
const noRatings = render(React.createElement(RatingOverview,{data:{averageRating:null,ratingCount:0,reviewCount:1,ratingDistribution:[]}}));
check(noRatings.includes('No star ratings yet')&&!noRatings.includes('No reviews yet'),'Written-only feedback is not mistaken for no reviews');

console.log(`PASS: ${checks} shared theme bootstrap, guest storage and star semantics checks. Visual dictionary checks live in dual-theme-design-system.cjs.`);
