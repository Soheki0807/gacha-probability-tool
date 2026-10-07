# プロジェクト固有ルール

- ガチャの数学計算は必ず `StatisticsService` で行う。JevのNoul値を数学的確率として扱わない。
- APIキーをガチャデータ、ログ、Gitに保存しない。
- API仕様の変更はTypeSafe公式資料を確認する。
- `Tests/StatisticsChecks.csproj` とReleaseビルドを検証する。
- Web版も統計計算は共有のC# `StatisticsService` を呼ぶ。ブラウザにはAPIキーを保存しない。
- CSV列はWindows版・Web版で同じ構成にし、相互読込を確認する。

## Notion開発管理の同期（必須）

- 管理先: Development Tasks（https://app.notion.com/p/6e52a2b8e6d44c7f9feb1962fa4e32ed）
- Notion上の正確な登録名: ガチャ確率検証ツール
- 実装、修正、設定変更、テスト、ビルド、commit、push、PR、Releaseの後、最終報告前に該当行のStatus、Priority、担当、種別、Git Branch、GitHub PR、完了条件、備考、最終確認日を更新し、再取得して確認する。
- 最終確認日は作業PCのローカル日付。秘密情報やローカル絶対パスは記録しない。
- 接続できなければ更新予定内容をHANDOFF.mdに残し、最終報告でNotion未同期と明記する。
