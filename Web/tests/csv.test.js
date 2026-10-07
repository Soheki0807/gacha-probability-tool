import test from 'node:test';
import assert from 'node:assert/strict';
import { exportCsv, importCsv } from '../wwwroot/csv.js';

test('CSV roundtrip preserves quoted Japanese fields', () => {
  const project = { version: 1, gachaName: 'ガチャ,"第1弾"', totalDraws: 10,
    categories: [
      { name: '★5\nキャラA', probabilityPercent: 0.3, actualCount: 1, wanted: true, groupName: '最高,レア' },
      { name: 'その他', probabilityPercent: 99.7, actualCount: 9, wanted: false, groupName: '' }
    ] };
  assert.deepEqual(importCsv(exportCsv(project)), project);
});

test('CSV rejects inconsistent draw counts and malformed quotes', () => {
  const good = 'gachaName,totalDraws,name,probabilityPercent,actualCount,wanted,groupName\nA,10,X,10,1,true,G\nA,11,Y,90,9,false,G';
  assert.throws(() => importCsv(good), /一致しません/);
  assert.throws(() => importCsv('gachaName,totalDraws,name,probabilityPercent,actualCount,wanted,groupName\nA,10,"X,10,1,true,G'), /閉じられていません/);
  assert.throws(() => importCsv('gachaName,totalDraws,name,probabilityPercent,actualCount,wanted,groupName\nA,10,X,,1,true,G'), /無効な数値/);
});
