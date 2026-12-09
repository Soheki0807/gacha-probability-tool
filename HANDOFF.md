# 引き継ぎ

## 現在の状態

- .NET 8 WinForms MVPを実装。
- 統計処理、JSON保存、DPAPI設定、Jev System One API連携を分離。
- 統計計算とJSON保存・読込の自動検証、Releaseビルドは成功。
- Jev実通信はAPIキーがないため未検証。
- GitHubリポジトリ: https://github.com/hayashi884S/gacha-probability-tool （mainへpush済み）。2026-12-09時点でpublicを確認。
- v1.0.0のWindows x64自己完結型単一exeとzipをpublish・起動確認後、GitHub Releasesへプレリリースとして登録済み: https://github.com/hayashi884S/gacha-probability-tool/releases/tag/v1.0.0
- Windows版にCSV入出力を追加。Web版を`Web/`に追加し、ローカルサーバーで統計・CSV/JSON・Jev判定を利用できる構成にした。Web版はAPIキーを毎回入力し、保存しない。
- v1.1.0のWindows版とローカルWeb版を自己完結型zipでGitHub Releasesへプレリリース登録済み: https://github.com/hayashi884S/gacha-probability-tool/releases/tag/v1.1.0
- CSV往復テスト、両exeの起動、Web画面・統計APIの動作確認済み。Jevの実通信はAPIキー未提供のため未確認。

## 次にやること

- 利用者のAPIキーで接続テストと判定結果表示を確認。
- UIの実操作確認と必要な配置調整。
- GitHub Pages版は統計計算とCSV/JSON入出力に対応。Jev APIのCORS制限により、Jev判定はローカル版で利用する。
- 別PCで作業を始める場合は上記GitHubリポジトリをcloneし、既存checkoutではpullしてから作業する。

## Notion同期

- 登録名: ガチャ確率検証ツール
- Development Tasksの「ガチャ確率検証ツール」行は作成済み。最終報告前に状態と日付を更新・再取得する。


## 2026-10-17 アプリ内更新機能の共通方針

- ユーザー依頼により、AGENTS.mdへ「最新版に更新」機能の実装・検証方針を追記した。exe単体と実行用ZIPが対象。MOD等は対象外。
- 各アプリ内からGitHub Releasesの正式版を確認し、取得・検証・展開・別プロセスでの入れ替え・再起動まで行う方針。設定・保存データ・認証情報は保持する。
- 本作業は指示・引き継ぎ資料の追記のみ。アプリ本体の実装、バージョン更新、Release配布は行っていない。
- 確認範囲: 文書差分とgit diff --check。実装を変更しないため、ビルド・動作テスト・更新実機テストは実施対象外。
- 次の作業者は既存ブランチ・PRの実装状況を確認し、未対応ならAGENTS.mdの条件に沿って更新機能を実装する。
- 別PCでは未保存変更を確認したうえでmainをpullし、AGENTS.mdと本記録を読んで作業を続ける。

## 2026-12-09 GitHub Pages版

- `Web/wwwroot/statistics.js` にC#統計サービスと同じ二項分布計算を実装。静的配信ではブラウザ内で計算し、ローカルWeb版では従来のC# APIを利用。
- GitHub PagesではJev判定を無効化。TypeSafe APIへのPagesオリジンからの事前確認は `400 Disallowed CORS origin` だった。
- `.github/workflows/pages.yml` で `Web/wwwroot` を公開。公開URL: https://hayashi884s.github.io/gacha-probability-tool/ 。GitHub Actionsのビルド・デプロイ成功と公開ページの統計計算を確認。
- `npm --prefix Web test` は5件成功。C#統計テスト、両Releaseビルド成功（NuGet脆弱性データ取得警告あり）。静的プレビューと公開ページで入力、カテゴリ追加、統計計算、Jev欄の無効化を確認。ローカルWeb APIのGET 405、POST計算成功も確認。Jev実通信はAPIキー未提供のため未確認。
