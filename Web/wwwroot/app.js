import { exportCsv, importCsv } from './csv.js';
import { calculateReport } from './statistics.js';
import { validateProject } from './validation.js';

const $ = id => document.getElementById(id);
const body = $('category-body');
const percent = (value, digits = 2) => value == null ? '算出不可' : `${(value * 100).toFixed(digits)}%`;
const number = (value, digits = 2) => Number(value).toFixed(digits);
const labels = {
  overallValid: '全体の排出結果は妥当', categoryBias: '特定カテゴリに偏りがある',
  wantedUnderperforming: '欲しい対象が下振れ', topGroupNormal: 'グループ全体は通常範囲',
  randomVariance: '偶然の範囲として説明可能', needMoreSamples: '追加試行が必要'
};
let dirty = false;
let loading = false;
let report = null;
let lastJev = null;
let localServer = false;

function status(message, error = false) {
  $('status').textContent = message;
  $('status').classList.toggle('error', error);
}

function cellInput(type, className, value, options = {}) {
  const input = document.createElement('input');
  input.type = type;
  input.className = className;
  if (type === 'checkbox') input.checked = !!value;
  else input.value = value ?? '';
  for (const [key, setting] of Object.entries(options)) input.setAttribute(key, setting);
  return input;
}

function addCategory(category = {}) {
  const row = document.createElement('tr');
  const fields = [
    cellInput('text', 'name', category.name ?? '', { 'aria-label': 'カテゴリ名' }),
    cellInput('number', 'probability', category.probabilityPercent ?? 0, { min: '0', max: '100', step: 'any', 'aria-label': '設定確率パーセント' }),
    cellInput('number', 'count', category.actualCount ?? 0, { min: '0', step: '1', 'aria-label': '排出数' }),
    cellInput('checkbox', 'wanted', category.wanted ?? false, { 'aria-label': '欲しい対象' }),
    cellInput('text', 'group', category.groupName ?? '', { 'aria-label': 'グループ名' })
  ];
  for (const field of fields) { const cell = row.insertCell(); cell.append(field); }
  const removeCell = row.insertCell();
  const remove = document.createElement('button');
  remove.type = 'button'; remove.className = 'delete-row'; remove.textContent = '×'; remove.setAttribute('aria-label', 'カテゴリ削除');
  remove.addEventListener('click', () => { row.remove(); markDirty(); });
  removeCell.append(remove);
  row.addEventListener('input', markDirty);
  row.addEventListener('change', markDirty);
  body.append(row);
  if (!loading) markDirty();
}

function readProject() {
  const project = {
    version: 1, gachaName: $('gacha-name').value.trim(), totalDraws: $('total-draws').valueAsNumber,
    categories: [...body.rows].map(row => ({
      name: row.querySelector('.name').value.trim(),
      probabilityPercent: row.querySelector('.probability').valueAsNumber,
      actualCount: row.querySelector('.count').valueAsNumber,
      wanted: row.querySelector('.wanted').checked,
      groupName: row.querySelector('.group').value.trim()
    }))
  };
  validateProject(project);
  if (lastJev) project.lastJevAnalysis = lastJev;
  return project;
}

function updateTotals() {
  const probabilities = [...body.querySelectorAll('.probability')].map(input => input.valueAsNumber);
  const counts = [...body.querySelectorAll('.count')].map(input => input.valueAsNumber);
  const draws = $('total-draws').valueAsNumber;
  if (![...probabilities, ...counts, draws].every(Number.isFinite)) {
    $('totals').textContent = '確率または排出数の入力値を確認してください。';
    return;
  }
  const sum = probabilities.reduce((a, b) => a + b, 0);
  const countSum = counts.reduce((a, b) => a + b, 0);
  $('totals').replaceChildren();
  const probability = document.createElement('span');
  probability.innerHTML = `設定確率合計 <strong>${sum.toFixed(2)}%</strong>`;
  const count = document.createElement('span');
  count.innerHTML = `排出数合計 <strong>${countSum} / ${draws}</strong>`;
  $('totals').append(probability, count);
  if (Math.abs(sum - 100) > 1e-7) addWarning('設定確率の合計が100%ではありません。');
  if (countSum !== draws) addWarning('排出数合計と総ガチャ回数が一致していません。');
}

function addWarning(message) {
  const warning = document.createElement('span');
  warning.className = 'warning'; warning.textContent = `⚠ ${message}`;
  $('totals').append(warning);
}

function markDirty() {
  if (loading) return;
  dirty = true; report = null; lastJev = null;
  $('save-state').textContent = '未保存';
  $('stat-content').hidden = true; $('stat-placeholder').hidden = false;
  $('jev-output').replaceChildren();
  const placeholder = document.createElement('p'); placeholder.className = 'placeholder'; placeholder.textContent = '判定結果はここに表示します。';
  $('jev-output').append(placeholder);
  updateTotals();
}

function detail(name, value) {
  const item = document.createElement('div');
  const label = document.createElement('span'); label.textContent = name;
  const strong = document.createElement('strong'); strong.textContent = value;
  item.append(label, strong); return item;
}

function showDetails(stat, row) {
  for (const item of $('result-body').rows) item.classList.remove('selected');
  row.classList.add('selected');
  const box = $('details'); box.replaceChildren();
  const heading = document.createElement('h3'); heading.textContent = stat.name;
  const grid = document.createElement('div'); grid.className = 'detail-grid';
  const direction = stat.actualCount < stat.expectedCount ? 'この結果以下' : 'この結果以上';
  const values = [
    ['設定確率', percent(stat.probability, 3)], ['実測確率', percent(stat.observedProbability, 3)],
    ['期待排出数', `${number(stat.expectedCount)}回`], ['実際の排出数', `${stat.actualCount}回`],
    ['期待値との差', `${number(stat.difference)}回`], ['期待値との差率', percent(stat.differenceRate)],
    [`${direction}になる数学的確率`, percent(stat.tailProbability)], ['統計評価', stat.evaluation]
  ];
  for (const [key, value] of values) grid.append(detail(key, value));
  box.append(heading, grid);
}

function resultRow(kind, stat) {
  const row = $('result-body').insertRow();
  const values = [kind, stat.name, percent(stat.probability, 3), percent(stat.observedProbability, 3),
    number(stat.expectedCount), stat.actualCount, percent(stat.tailProbability), stat.evaluation];
  values.forEach((value, index) => {
    const cell = row.insertCell();
    if (index === 1) {
      const button = document.createElement('button'); button.type = 'button'; button.className = 'result-select';
      button.textContent = value; button.addEventListener('click', () => showDetails(stat, row)); cell.append(button);
    } else cell.textContent = String(value);
  });
  return row;
}

function showReport(result) {
  report = result;
  $('result-body').replaceChildren();
  let first;
  for (const stat of result.categories) {
    const row = resultRow('カテゴリ', stat);
    first ??= row;
  }
  if (result.wanted) resultRow('欲しい対象', result.wanted);
  for (const stat of result.groups) resultRow('グループ', stat);
  $('stat-placeholder').hidden = true; $('stat-content').hidden = false;
  if (first) showDetails(result.categories[0], first);
}

async function request(path, data) {
  const response = await fetch(path, { method: 'POST', headers: { 'Content-Type': 'application/json' },
    cache: 'no-store', credentials: 'omit', body: JSON.stringify(data) });
  let payload;
  try { payload = await response.json(); } catch { throw new Error('サーバーから有効なJSONが返りませんでした。'); }
  if (!response.ok) throw new Error(payload.error || payload.detail || `HTTP ${response.status}`);
  return payload;
}

async function calculate() {
  try {
    const project = readProject();
    $('calculate').disabled = true; status('統計計算中...');
    showReport(localServer ? await request('api/calculate', project) : calculateReport(project));
    status('統計計算が完了しました。');
    return project;
  } catch (error) { status(error.message, true); return null; }
  finally { $('calculate').disabled = false; }
}

async function detectServer() {
  try {
    const response = await fetch('api/calculate', { cache: 'no-store', credentials: 'omit' });
    if (response.status !== 405) throw new Error('ローカルサーバーではありません。');
    localServer = true;
    $('api-key').disabled = false;
    $('analyze').disabled = false;
  } catch {
    localServer = false;
    $('api-key').disabled = true;
    $('analyze').disabled = true;
    $('jev-help').textContent = 'GitHub PagesではJev APIへの直接通信が許可されていません。統計解析とCSV/JSON入出力を利用できます。Jev判定はローカルWeb版をご利用ください。';
    $('site-description').textContent = '排出結果をブラウザ内で統計計算します。CSV・JSONの入出力にも対応します。';
  }
}

function showJev(result) {
  lastJev = result;
  dirty = true; $('save-state').textContent = '未保存';
  $('jev-output').replaceChildren();
  for (const [key, label] of Object.entries(labels)) {
    const score = result.scores?.[key];
    if (!Number.isFinite(score)) continue;
    const item = document.createElement('div'); item.className = 'jev-item';
    const name = document.createElement('span'); name.textContent = label;
    const bar = document.createElement('div'); bar.className = 'bar';
    const fill = document.createElement('span'); fill.style.width = `${Math.max(0, Math.min(100, score * 100))}%`;
    bar.append(fill);
    const value = document.createElement('strong'); value.textContent = percent(score, 0);
    item.append(name, bar, value); $('jev-output').append(item);
  }
}

async function analyze() {
  const keyBox = $('api-key');
  const apiKey = keyBox.value.trim();
  keyBox.value = '';
  if (!apiKey) { status('Jev APIキーを入力してください。', true); return; }
  const project = report ? (() => { try { return readProject(); } catch (error) { status(error.message, true); return null; } })() : await calculate();
  if (!project) return;
  $('analyze').disabled = true; status('Jevで解析中...');
  try {
    const result = await request('api/jev', { project, apiKey });
    showJev(result); status('Jev判定が完了しました。');
  } catch (error) { status(`Jev判定に失敗しました: ${error.message}`, true); }
  finally { $('analyze').disabled = false; }
}

function safeFileName() {
  return ($('gacha-name').value.trim() || 'gacha').replace(/[\\/:*?"<>|]/g, '_').slice(0, 80);
}

function download(name, content, type) {
  const url = URL.createObjectURL(new Blob([content], { type }));
  const link = document.createElement('a'); link.href = url; link.download = name;
  document.body.append(link); link.click(); link.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

function exportFile(format) {
  try {
    const project = readProject();
    if (format === 'csv') download(`${safeFileName()}.csv`, exportCsv(project), 'text/csv;charset=utf-8');
    else download(`${safeFileName()}.gacha`, JSON.stringify(project, null, 2), 'application/json;charset=utf-8');
    dirty = false; $('save-state').textContent = '書出済み'; status(`${format.toUpperCase()}を書き出しました。`);
  } catch (error) { status(error.message, true); }
}

async function loadProject(project, markDirty) {
  if (project.version !== 1) throw new Error(`対応していないファイルバージョン: ${project.version}`);
  validateProject(project);
  loading = true;
  try {
    $('gacha-name').value = project.gachaName ?? '';
    $('total-draws').value = project.totalDraws;
    body.replaceChildren();
    project.categories.forEach(addCategory);
    lastJev = project.lastJevAnalysis ?? null;
    dirty = markDirty; $('save-state').textContent = markDirty ? '未保存' : '読込済み';
    updateTotals();
  } finally { loading = false; }
  const loaded = await calculate();
  if (loaded && lastJev) showJev(lastJev);
  dirty = markDirty; $('save-state').textContent = markDirty ? '未保存' : '読込済み';
}

async function importFile(file) {
  if (!file) return;
  if (dirty && !confirm('未保存の変更を破棄してファイルを読み込みますか？')) return;
  try {
    const text = await file.text();
    const isCsv = file.name.toLowerCase().endsWith('.csv');
    const project = isCsv ? importCsv(text) : JSON.parse(text);
    await loadProject(project, isCsv);
    status(`${file.name} を読み込みました。`);
  } catch (error) { status(`読込に失敗しました: ${error.message}`, true); }
}

function newProject() {
  if (dirty && !confirm('未保存の変更を破棄して新規作成しますか？')) return;
  loading = true; $('gacha-name').value = ''; $('total-draws').value = 0; body.replaceChildren(); addCategory(); loading = false;
  report = null; lastJev = null; dirty = false; $('save-state').textContent = '新規';
  $('stat-content').hidden = true; $('stat-placeholder').hidden = false;
  $('jev-output').textContent = '判定結果はここに表示します。';
  updateTotals(); status('新規データを作成しました。');
}

$('add-category').addEventListener('click', () => addCategory());
$('gacha-name').addEventListener('input', markDirty);
$('total-draws').addEventListener('input', markDirty);
$('calculate').addEventListener('click', calculate);
$('analyze').addEventListener('click', analyze);
$('new-project').addEventListener('click', newProject);
$('export-csv').addEventListener('click', () => exportFile('csv'));
$('export-json').addEventListener('click', () => exportFile('json'));
$('import-file').addEventListener('click', () => $('file-input').click());
$('file-input').addEventListener('change', async event => { await importFile(event.target.files?.[0]); event.target.value = ''; });
window.addEventListener('beforeunload', event => { if (dirty) { event.preventDefault(); event.returnValue = ''; } });
loading = true;
addCategory({ name: '', probabilityPercent: 0, actualCount: 0 });
loading = false; dirty = false; $('save-state').textContent = '新規'; updateTotals();
detectServer();
