export function validateProject(project) {
  if (!project || !Number.isInteger(project.totalDraws) || project.totalDraws < 0 || project.totalDraws > 2147483647) {
    throw new Error('総ガチャ回数は0以上の整数にしてください。');
  }
  if (!Array.isArray(project.categories) || project.categories.length === 0) throw new Error('カテゴリを1件以上追加してください。');
  for (const category of project.categories) {
    if (!String(category.name ?? '').trim()) throw new Error('カテゴリ名を入力してください。');
    if (!Number.isFinite(category.probabilityPercent) || category.probabilityPercent < 0 || category.probabilityPercent > 100) {
      throw new Error(`「${category.name}」の設定確率は0～100%にしてください。`);
    }
    if (!Number.isInteger(category.actualCount) || category.actualCount < 0 || category.actualCount > project.totalDraws) {
      throw new Error(`「${category.name}」の排出数は0～総ガチャ回数にしてください。`);
    }
  }
  return project;
}
