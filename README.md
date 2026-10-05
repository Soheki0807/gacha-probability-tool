# ガチャ確率検証ツール

.NET 8 / WinForms のWindowsデスクトップアプリです。カテゴリ、欲しい対象、グループの期待値・実測率・二項分布片側確率をローカルで計算します。Jev AI判定は別枠に表示し、数学的確率とは区別します。

## 起動

Windowsで.NET 8 SDKを入れ、リポジトリ直下で次を実行します。

```powershell
dotnet run --project GachaProbabilityTool.csproj
```

## 検証とビルド

```powershell
dotnet run --project Tests/StatisticsChecks.csproj
dotnet build GachaProbabilityTool.csproj -c Release
```

## Windows向けリリース

`v1.0.0`はWindows x64向けの自己完結型単一exeです。GitHub Releasesからexeまたはzipを取得し、exeを起動してください。.NET 8ランタイムを別途インストールする必要はありません。Jev機能には利用者のAPIキーとインターネット接続が必要です。

同じ形式で再ビルドする場合:

```powershell
dotnet publish GachaProbabilityTool.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishReadyToRun=false -o work/publish
```

## 使い方

1. ガチャ名、総ガチャ回数、カテゴリごとの名称・設定確率（%）・排出数を入力します。必要なら「欲しい」とグループを指定します。
2. 「確率計算」で統計結果を表示します。片側確率は、期待値より少ないとき `P(X <= k)`、それ以外は `P(X >= k)` です。
3. Jevを使う場合は「設定 > Jev API設定」でAPIキーを設定し、接続テスト後に「Jev判定」を実行します。API URLは公式の `https://api.typesafe.ai/v1/systemone` が初期値です。
4. ファイルメニューから `.gacha`（JSON）形式で保存・再読込できます。

APIキーはガチャデータに含まず、Windows DPAPIのCurrentUserで暗号化して `%LOCALAPPDATA%/GachaProbabilityTool/settings.json` に保存します。同じWindowsユーザーでのみ復号できます。Jevの判定には外部APIへガチャ名と入力・統計データを送信します。接続テストもAPI呼び出しを1回行います。

設定確率合計と排出数合計が一致しない場合は警告を出します。カテゴリが全排出を網羅していない場合も計算できます。集計対象の確率が100%超、または排出数が総試行数を超える場合、その集計の二項分布確率は算出しません。

JevのAPI形式は[TypeSafe公式API資料](https://docs.typesafe.ai/api)に基づきます。実際のAPI呼び出しには利用者のキーが必要です。
