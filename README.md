# ガチャ確率検証ツール

.NET 8 / WinForms のWindowsデスクトップ版、Jev判定も使えるローカルWeb版、統計計算とCSV/JSON入出力を使えるGitHub Pages版があります。デスクトップ版とローカルWeb版はC#の共通サービス、Pages版はブラウザ内で期待値・実測率・二項分布片側確率を計算します。Jev AI判定は数学的確率とは区別します。

## 起動

Windowsで.NET 8 SDKを入れ、リポジトリ直下で次を実行します。

```powershell
dotnet run --project GachaProbabilityTool.csproj
```

## ローカルWeb版

Windowsまたは.NET 8 SDKが動くPCで以下を実行し、ブラウザで `http://127.0.0.1:5187/` を開きます。

```powershell
dotnet run --project Web/GachaProbabilityTool.Web.csproj
```

Web版もカテゴリ編集、統計計算、CSV/JSON入出力、Jev判定に対応します。JevのAPIキーは判定ボタンを押すたびに入力し、判定後に入力欄を空にします。ブラウザの保存領域やサーバーの設定ファイルには保存しません。サーバーはこのPCのループバックアドレスにだけ待ち受けます。Jev判定時は入力データと計算済み結果をTypeSafe APIへ送信します。

## GitHub Pages版

[ブラウザで開く](https://hayashi884s.github.io/gacha-probability-tool/)と、サーバーやインストールなしで統計計算、CSV/JSON入出力を使えます。計算はブラウザ内で実行します。入力データやAPIキーはGitHub Pagesへ送信しません。JSON保存・CSV書出は端末へのダウンロードです。

GitHub PagesではJev APIへの直接通信がCORSで拒否されるため、Jev判定欄は無効です。Jev判定が必要な場合はローカルWeb版またはWindows版を使ってください。公開は `.github/workflows/pages.yml` が `Web/wwwroot` を配信します。

## 検証とビルド

```powershell
dotnet run --project Tests/StatisticsChecks.csproj
npm --prefix Web test
dotnet build GachaProbabilityTool.csproj -c Release
dotnet build Web/GachaProbabilityTool.Web.csproj -c Release
```

## Windows向けリリース

`v1.1.0`はWindows x64向けの自己完結型配布です。GitHub ReleasesにはWindows版とローカルWeb版のzipを分けて添付します。.NET 8ランタイムの追加インストールは不要です。Web版はzipを展開し、同梱の `README-Web.md` に従って起動してください。Jev機能には利用者のAPIキーとインターネット接続が必要です。

同じ形式で再ビルドする場合:

```powershell
dotnet publish GachaProbabilityTool.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishReadyToRun=false -o work/publish
```

## 使い方

1. ガチャ名、総ガチャ回数、カテゴリごとの名称・設定確率（%）・排出数を入力します。必要なら「欲しい」とグループを指定します。
2. 「確率計算」で統計結果を表示します。片側確率は、期待値より少ないとき `P(X <= k)`、それ以外は `P(X >= k)` です。
3. Jevを使う場合は「設定 > Jev API設定」でAPIキーを設定し、接続テスト後に「Jev判定」を実行します。API URLは公式の `https://api.typesafe.ai/v1/systemone` が初期値です。
4. ファイルメニューから `.gacha`（JSON）形式で保存・再読込できます。CSVの読込・書出にも対応します。

## CSV形式

1行目は次の列名をこの順序で記載します。UTF-8（BOMあり・なしの両方）を読み込めます。書出はExcelで開きやすいUTF-8 BOM付きです。

```csv
gachaName,totalDraws,name,probabilityPercent,actualCount,wanted,groupName
ゲームA,500,超レア・欲しい,0.3,1,true,最高レア
ゲームA,500,通常,99.7,499,false,通常
```

`probabilityPercent`は`0.3`で0.3%を表します。`wanted`は`true`/`false`です。各行のガチャ名と総回数は同じ値にしてください。名称やグループにカンマ、引用符、改行を含める場合はCSV標準の引用符で囲みます。CSVにはJev判定結果を含めません。これを保存する場合はJSON形式を使用してください。

APIキーはガチャデータに含まず、Windows DPAPIのCurrentUserで暗号化して `%LOCALAPPDATA%/GachaProbabilityTool/settings.json` に保存します。同じWindowsユーザーでのみ復号できます。Jevの判定には外部APIへガチャ名と入力・統計データを送信します。接続テストもAPI呼び出しを1回行います。

設定確率合計と排出数合計が一致しない場合は警告を出します。カテゴリが全排出を網羅していない場合も計算できます。集計対象の確率が100%超、または排出数が総試行数を超える場合、その集計の二項分布確率は算出しません。

JevのAPI形式は[TypeSafe公式API資料](https://docs.typesafe.ai/api)に基づきます。実際のAPI呼び出しには利用者のキーが必要です。
