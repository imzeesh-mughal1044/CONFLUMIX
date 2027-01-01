import ExcelJS from "exceljs";

/** Browser workbook I/O. Formula cells are read as text and never evaluated. */
export async function readSpreadsheet(file: File): Promise<unknown[][]> {
  if (file.name.toLowerCase().endsWith(".csv")) return parseSpreadsheetCsv(await file.text());
  const workbook = new ExcelJS.Workbook();
  await workbook.xlsx.load(await file.arrayBuffer());
  const sheet = workbook.worksheets[0];
  if (!sheet) throw new Error("The workbook contains no sheets.");
  const rows: unknown[][] = [];
  sheet.eachRow({ includeEmpty: true }, row => {
    rows.push(Array.from({ length: sheet.columnCount }, (_, index) => row.getCell(index + 1).text));
  });
  return rows;
}

export function parseSpreadsheetCsv(text: string): string[][] {
  const rows: string[][] = [];
  let row: string[] = [], cell = "", quoted = false;
  text = text.replace(/^\uFEFF/, "");
  for (let index = 0; index < text.length; index++) {
    const character = text[index];
    if (character === '"') {
      if (quoted && text[index + 1] === '"') { cell += '"'; index++; }
      else quoted = !quoted;
    } else if (!quoted && (character === "," || character === "\n" || character === "\r")) {
      row.push(cell); cell = "";
      if (character !== ",") {
        rows.push(row); row = [];
        if (character === "\r" && text[index + 1] === "\n") index++;
      }
    } else cell += character;
  }
  if (quoted) throw new Error("The CSV contains an unclosed quoted field.");
  if (cell || row.length) { row.push(cell); rows.push(row); }
  return rows;
}

export async function downloadSpreadsheet(rows: unknown[][], filename: string, sheetName: string) {
  const workbook = new ExcelJS.Workbook();
  const sheet = workbook.addWorksheet(sheetName);
  rows.forEach(row => sheet.addRow(row.map(value => String(value ?? ""))));
  const bytes = await workbook.xlsx.writeBuffer();
  const url = URL.createObjectURL(new Blob([bytes as BlobPart], { type: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" }));
  const link = document.createElement("a");
  link.href = url; link.download = filename; link.click();
  setTimeout(() => URL.revokeObjectURL(url), 0);
}
