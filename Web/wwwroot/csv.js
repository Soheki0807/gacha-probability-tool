import { validateProject } from './validation.js';

export const CSV_HEADER = ['gachaName', 'totalDraws', 'name', 'probabilityPercent', 'actualCount', 'wanted', 'groupName'];

function quote(value) {
  const text = String(value ?? '');
  return /[",\r\n]/.test(text) ? `"${text.replaceAll('"', '""')}"` : text;
}

export function exportCsv(project) {
  validateProject(project);
  const lines = [CSV_HEADER.join(',')];
  for (const category of project.categories) {
    lines.push([project.gachaName ?? '', project.totalDraws, category.name,
      category.probabilityPercent, category.actualCount, !!category.wanted, category.groupName ?? ''].map(quote).join(','));
  }
  return '\uFEFF' + lines.join('\r\n') + '\r\n';
}

function parseRows(text) {
  const rows = [];
  let row = [], field = '', quoted = false, afterQuote = false;
  for (let i = 0; i < text.length; i++) {
    const char = text[i];
    if (quoted) {
      if (char === '"' && text[i + 1] === '"') { field += '"'; i++; }
      else if (char === '"') { quoted = false; afterQuote = true; }
      else field += char;
    } else if (afterQuote) {
      if (char === ',') { row.push(field); field = ''; afterQuote = false; }
      else if (char === '\r' || char === '\n') {
        row.push(field); rows.push(row); row = []; field = ''; afterQuote = false;
        if (char === '\r' && text[i + 1] === '\n') i++;
      } else throw new Error('CSVの引用符の後に余分な文字があります。');
    } else if (char === '"') {
      if (field) throw new Error('CSVの引用符の位置を確認してください。');
      quoted = true;
    } else if (char === ',') { row.push(field); field = ''; }
    else if (char === '\r' || char === '\n') {
      row.push(field); rows.push(row); row = []; field = '';
      if (char === '\r' && text[i + 1] === '\n') i++;
    } else field += char;
  }
  if (quoted) throw new Error('CSVの引用符が閉じられていません。');
  if (field || row.length || afterQuote) { row.push(field); rows.push(row); }
  return rows;
}

export function importCsv(text) {
  const rows = parseRows(text.replace(/^\uFEFF/, ''));
  if (!rows.length || rows[0].length !== CSV_HEADER.length || !rows[0].every((value, i) => value.toLowerCase() === CSV_HEADER[i].toLowerCase())) {
    throw new Error(`CSVの先頭行は ${CSV_HEADER.join(',')} にしてください。`);
  }
  const project = { version: 1, gachaName: '', totalDraws: 0, categories: [] };
  for (let i = 1; i < rows.length; i++) {
    const fields = rows[i];
    if (fields.length !== CSV_HEADER.length) throw new Error(`CSVの${i + 1}行目は${CSV_HEADER.length}列にしてください。`);
    const draws = Number(fields[1]);
    const probability = Number(fields[3]);
    const count = Number(fields[4]);
    const wantedText = fields[5].trim().toLowerCase();
    if (!fields[1].trim() || !fields[3].trim() || !fields[4].trim() ||
      !Number.isInteger(draws) || draws < 0 || !Number.isFinite(probability) || !Number.isInteger(count) ||
      !['true', 'false', '1', '0', 'はい', 'いいえ'].includes(wantedText)) {
      throw new Error(`CSVの${i + 1}行目に無効な数値またはwanted値があります。`);
    }
    if (i === 1) { project.gachaName = fields[0]; project.totalDraws = draws; }
    else if (project.gachaName !== fields[0] || project.totalDraws !== draws) throw new Error(`CSVの${i + 1}行目のガチャ名または総回数が一致しません。`);
    project.categories.push({ name: fields[2], probabilityPercent: probability, actualCount: count,
      wanted: ['true', '1', 'はい'].includes(wantedText), groupName: fields[6] });
  }
  return validateProject(project);
}
