# 引き継ぎ

## 現在の状態

- .NET 8 WinForms MVPを実装。
- 統計処理、JSON保存、DPAPI設定、Jev System One API連携を分離。
- 統計計算とJSON保存・読込の自動検証、Releaseビルドは成功。
- Jev実通信はAPIキーがないため未検証。
- 非公開GitHubリポジトリ: https://github.com/hayashi884S/gacha-probability-tool （mainへpush済み）。
- v1.0.0のWindows x64自己完結型単一exeとzipをpublish・起動確認後、GitHub Releasesへプレリリースとして登録済み: https://github.com/hayashi884S/gacha-probability-tool/releases/tag/v1.0.0

## 次にやること

- 利用者のAPIキーで接続テストと判定結果表示を確認。
- UIの実操作確認と必要な配置調整。
- 別PCで作業を始める場合は上記GitHubリポジトリをcloneし、既存checkoutではpullしてから作業する。

## Notion同期

- 登録名: ガチャ確率検証ツール
- Development Tasksの「ガチャ確率検証ツール」行は作成済み。最終報告前に状態と日付を更新・再取得する。
