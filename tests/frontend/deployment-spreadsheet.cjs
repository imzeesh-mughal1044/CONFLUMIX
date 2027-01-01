const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { createRequire } = require('node:module');
const requireWeb = createRequire(path.resolve('apps/web/package.json'));
const ts = requireWeb('typescript');
const ExcelJS = requireWeb('exceljs');
function source(filename, imports = {}) {
  const text = fs.readFileSync(filename, 'utf8');
  const code = ts.transpileModule(text, { compilerOptions: { module: ts.ModuleKind.CommonJS, esModuleInterop: true, target: ts.ScriptTarget.ES2022 } }).outputText;
  const module = { exports: {} };
  new Function('require', 'module', 'exports', code)(name => imports[name] ?? (name.startsWith('@/') ? {} : requireWeb(name)), module, module.exports);
  return module.exports;
}
(async () => {
  const sheet = source('apps/web/src/services/spreadsheet.ts');
  const trove = source('apps/web/src/services/import-export.ts', { './spreadsheet': sheet });
  assert.deepEqual(sheet.parseSpreadsheetCsv('\uFEFFProduct Name,Description\r\n"Reading, lamp","First line\nSecond ""quoted"" line"\r\n'), [['Product Name', 'Description'], ['Reading, lamp', 'First line\nSecond "quoted" line']]);
  assert.throws(() => sheet.parseSpreadsheetCsv('name\n"unfinished'), /unclosed/);
  const csv = await trove.parseProductFile(new File(['Product Name,Price,Quantity\r\nReading lamp,2500,2'], 'demo.csv'));
  assert.equal(csv.rows[0]['Product Name'], 'Reading lamp');
  assert.equal(csv.rows[0].Price, '2500');
  const workbook = new ExcelJS.Workbook();
  workbook.addWorksheet('Products').addRows([['Product Name', 'Price', 'Quantity'], ['School bag', 1200, 3]]);
  const bytes = await workbook.xlsx.writeBuffer();
  const parsed = await trove.parseProductFile(new File([bytes], 'demo.xlsx'));
  assert.equal(parsed.rows[0]['Product Name'], 'School bag');
  assert.equal(parsed.rows[0].Price, '1200');
  assert.equal(parsed.rows[0].Quantity, '3');
  await assert.rejects(trove.parseProductFile(new File(['Title,Title\nA,B'], 'duplicate.csv')), /unique/);
  await assert.rejects(trove.parseProductFile(new File(['Product Name\n'], 'empty.csv')), /header row/);
  let blob, filename;
  global.document = { createElement: () => ({ set href(value) {}, set download(value) { filename = value; }, click() {} }) };
  const original = URL.createObjectURL;
  URL.createObjectURL = value => { blob = value; return 'blob:test'; };
  try {
    await sheet.downloadSpreadsheet([['Title'], ['=1+1']], 'safe.xlsx', 'Products');
    assert.equal(filename, 'safe.xlsx');
    const output = new ExcelJS.Workbook();
    await output.xlsx.load(await blob.arrayBuffer());
    assert.equal(output.worksheets[0].getCell('A2').value, '=1+1');
    assert.equal(output.worksheets[0].getCell('A2').type, ExcelJS.ValueType.String);
  } finally { URL.createObjectURL = original; }
  console.log('PASS 12 spreadsheet regression assertions: real XLSX/CSV parsing, validation and safe literal export; no server writes.');
})().catch(error => { console.error(error); process.exitCode = 1; });
