import test from 'node:test';
import assert from 'node:assert/strict';
import { binomialCdf, binomialSurvival, calculateReport } from '../wwwroot/statistics.js';

function close(actual, expected, tolerance = 1e-10) {
  assert.ok(Math.abs(actual - expected) <= tolerance, `expected ${expected}, got ${actual}`);
}

test('binomial tails match exact small cases and rare events', () => {
  close(binomialCdf(10, 0.5, 2), 56 / 1024);
  close(binomialSurvival(10, 0.5, 8), 56 / 1024);
  close(binomialCdf(500, 0.003, 1), Math.pow(0.997, 500) + 500 * 0.003 * Math.pow(0.997, 499), 1e-9);
  close(binomialCdf(10, 0, 0), 1);
  close(binomialSurvival(10, 0, 1), 0);
});

test('wanted and groups use summed probabilities and counts', () => {
  const report = calculateReport({ version: 1, gachaName: '検証', totalDraws: 500, categories: [
    { name: 'A', probabilityPercent: 0.3, actualCount: 1, wanted: true, groupName: '最高レア' },
    { name: 'B', probabilityPercent: 0.7, actualCount: 4, wanted: true, groupName: '最高レア' },
    { name: 'その他', probabilityPercent: 99, actualCount: 495, wanted: false, groupName: '' }
  ] });
  close(report.wanted.probability, 0.01);
  close(report.wanted.expectedCount, 5);
  close(report.groups[0].expectedCount, 5);
  assert.equal(report.totalActualCount, 500);
});

test('invalid aggregate is displayed without pretending to have a tail probability', () => {
  const report = calculateReport({ version: 1, totalDraws: 1, categories: [
    { name: 'A', probabilityPercent: 100, actualCount: 1, wanted: true, groupName: 'X' },
    { name: 'B', probabilityPercent: 100, actualCount: 1, wanted: true, groupName: 'X' }
  ] });
  assert.equal(report.wanted.tailProbability, null);
  assert.equal(report.groups[0].evaluation, '集計値を確認');
});
