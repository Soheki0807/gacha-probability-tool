import { validateProject } from './validation.js';

export const THRESHOLDS = Object.freeze({ normal: 0.10, slight: 0.05, rare: 0.01 });

function logGamma(value) {
  const coefficients = [0.99999999999980993, 676.5203681218851, -1259.1392167224028,
    771.32342877765313, -176.61502916214059, 12.507343278686905,
    -0.13857109526572012, 9.9843695780195716e-6, 1.5056327351493116e-7];
  if (value < 0.5) return Math.log(Math.PI) - Math.log(Math.sin(Math.PI * value)) - logGamma(1 - value);
  const z = value - 1;
  let sum = coefficients[0];
  for (let i = 1; i < coefficients.length; i++) sum += coefficients[i] / (z + i);
  const t = z + 7.5;
  return 0.5 * Math.log(2 * Math.PI) + (z + 0.5) * Math.log(t) - t + Math.log(sum);
}

function betaFraction(a, b, x) {
  const tiny = 1e-300;
  let c = 1;
  let d = 1 - (a + b) * x / (a + 1);
  if (Math.abs(d) < tiny) d = tiny;
  d = 1 / d;
  let result = d;
  for (let m = 1; m <= 10000; m++) {
    let coefficient = m * (b - m) * x / ((a + 2 * m - 1) * (a + 2 * m));
    d = 1 + coefficient * d;
    if (Math.abs(d) < tiny) d = tiny;
    c = 1 + coefficient / c;
    if (Math.abs(c) < tiny) c = tiny;
    d = 1 / d;
    result *= d * c;
    coefficient = -(a + m) * (a + b + m) * x / ((a + 2 * m) * (a + 2 * m + 1));
    d = 1 + coefficient * d;
    if (Math.abs(d) < tiny) d = tiny;
    c = 1 + coefficient / c;
    if (Math.abs(c) < tiny) c = tiny;
    d = 1 / d;
    const delta = d * c;
    result *= delta;
    if (Math.abs(delta - 1) < 3e-14) return result;
  }
  throw new Error('二項分布の計算が収束しませんでした。');
}

function regularizedBeta(a, b, x) {
  if (x <= 0) return 0;
  if (x >= 1) return 1;
  const factor = Math.exp(logGamma(a + b) - logGamma(a) - logGamma(b) + a * Math.log(x) + b * Math.log1p(-x));
  const result = x < (a + 1) / (a + b + 2)
    ? factor * betaFraction(a, b, x) / a
    : 1 - factor * betaFraction(b, a, 1 - x) / b;
  return Math.max(0, Math.min(1, result));
}

export function binomialCdf(draws, probability, count) {
  if (count < 0) return 0;
  if (count >= draws || probability === 0) return 1;
  if (probability === 1) return 0;
  return regularizedBeta(draws - count, count + 1, 1 - probability);
}

export function binomialSurvival(draws, probability, count) {
  if (count <= 0) return 1;
  if (count > draws || probability === 0) return 0;
  if (probability === 1) return 1;
  return regularizedBeta(count, draws - count + 1, probability);
}

function evaluate(tail) {
  if (tail >= THRESHOLDS.normal) return '通常の範囲';
  if (tail >= THRESHOLDS.slight) return 'やや珍しい';
  if (tail >= THRESHOLDS.rare) return 'かなり珍しい';
  return '非常に珍しい';
}

function one(name, probability, count, draws) {
  const expectedCount = draws * probability;
  const valid = probability <= 1 && count <= draws;
  const tailProbability = !valid ? null : count < expectedCount
    ? binomialCdf(draws, probability, count) : binomialSurvival(draws, probability, count);
  return {
    name, probability, observedProbability: draws === 0 ? 0 : count / draws,
    expectedCount, actualCount: count, difference: count - expectedCount,
    differenceRate: expectedCount === 0 ? null : (count - expectedCount) / expectedCount,
    tailProbability, evaluation: valid ? evaluate(tailProbability) : '集計値を確認'
  };
}

export function calculateReport(project) {
  validateProject(project);
  const categories = project.categories.map(category =>
    one(category.name, category.probabilityPercent / 100, category.actualCount, project.totalDraws));
  const wantedItems = project.categories.filter(category => category.wanted);
  const wanted = wantedItems.length === 0 ? null : one('欲しい対象',
    wantedItems.reduce((sum, category) => sum + category.probabilityPercent, 0) / 100,
    wantedItems.reduce((sum, category) => sum + category.actualCount, 0), project.totalDraws);
  const grouped = new Map();
  for (const category of project.categories) {
    const group = String(category.groupName ?? '').trim();
    if (!group) continue;
    const current = grouped.get(group) ?? { probability: 0, count: 0 };
    current.probability += category.probabilityPercent;
    current.count += category.actualCount;
    grouped.set(group, current);
  }
  const groups = [...grouped].map(([name, value]) =>
    one(name, value.probability / 100, value.count, project.totalDraws));
  return {
    categories, wanted, groups,
    totalProbabilityPercent: project.categories.reduce((sum, category) => sum + category.probabilityPercent, 0),
    totalActualCount: project.categories.reduce((sum, category) => sum + category.actualCount, 0)
  };
}
