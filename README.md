# InfraSpecKit

[![CI](https://github.com/yomacky95/infra-spec-kit/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/yomacky95/infra-spec-kit/actions/workflows/ci.yml)
[![NuGet バージョン](https://img.shields.io/nuget/v/infraspeckit.svg)](https://www.nuget.org/packages/infraspeckit)
[![NuGet 累計ダウンロード数](https://img.shields.io/nuget/dt/infraspeckit.svg)](https://www.nuget.org/packages/infraspeckit#versions-body-tab)
[MIT](LICENSE)

**1つの YAML から、インフラ設計書と構成テストを作成する .NET CLI です。**

設計レビューでは Excel や HTML で設定の意味を読み、構築後は同じ YAML で構成を検査します。設計の変更と実環境の不一致を分けて追跡できます。リソースの作成・変更は行いません。

[チュートリアル](docs/tutorial.md) · [コマンド一覧](docs/cli-reference.md) · [サンプル](samples) · [AI エージェント用 Skill](.agents/skills/use-infraspeckit/SKILL.md) · [変更履歴](CHANGELOG.md) · [開発状況](docs/development-status.md)

## 最初の構成テスト

[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) があれば、`dnx` で [NuGet 版 1.9.0](https://www.nuget.org/packages/infraspeckit/1.9.0) を試せます。初回はパッケージの取得にネットワークを使います。.NET がない場合は[単体版の動作確認範囲](#単体版)をご確認ください。ソースの取得やクラウドへのログインは不要です。

新規または空の `demo` フォルダーに、架空の注文処理サービスの設計と保存データを生成します。

```sh
dnx infraspeckit@1.9.0 -- init --output demo
dnx infraspeckit@1.9.0 -- validate demo/design.yaml
dnx infraspeckit@1.9.0 -- render demo/design.yaml --format html --output demo/design.html
dnx infraspeckit@1.9.0 -- preflight demo/design.yaml --snapshot demo/snapshot.json
dnx infraspeckit@1.9.0 -- test demo/design.yaml --snapshot demo/snapshot.json --report demo/result.html
```

`preflight` は設計と保存データの対応を調べます。`ready` なら比較の準備ができています。続く `test` の最終行が次のようになれば、設計した2項目が保存データと一致しています。

```text
Result PASS | PASS 2 FAIL 0 ERROR 0 SKIP 0
```

`demo/design.html` で設計を、`demo/result.html` で判定を確認できます。**既存の出力は上書きしません。** [チュートリアル](docs/tutorial.md#不一致を試す)では、保存データの容量を変えて不一致を再現します。

### 帳票に日本語の項目名を付ける

手元の設計から表示カタログのひな形を作れます。上の `demo` を使って試すには、次の3行を実行します。

```sh
dnx infraspeckit@1.9.0 -- catalog scaffold demo/design.yaml --output demo/catalogs
dnx infraspeckit@1.9.0 -- catalog plan demo/design.yaml --catalog demo/catalogs
dnx infraspeckit@1.9.0 -- catalog coverage demo/design.yaml --catalog demo/catalogs
```

ひな形の表示名は2つともパスのままです。`plan` は修正箇所を `UPDATE` で2件、`coverage` は不足件数を `missing 2/2` と表示し、どちらも終了コード 1 を返します。[チュートリアルの続き](docs/tutorial.md#注文受付の表示名を編集する)では、設計値を保ったまま、Excel と HTML に「同時に受け付ける注文数」「外部からのアクセス」と表示します。

設計を変更したら、既存のカタログに対して `catalog plan` を実行します。追加（`ADD`）、修正（`UPDATE`）、保護対象の確認（`REVIEW`）を区別でき、ファイルは変更されません。[編集前後を比べる演習](docs/tutorial.md#発展編-既存のカタログを手直しする)で試せます。

CI で編集案を読む場合は `catalog plan` に `--format json` を付けます。`review` は人の確認が必要な項目です。[同じ設定が追加・修正・要確認に変わる例](docs/tutorial.md#json-で編集案を読み分ける)で判断の違いを確認できます。

### Excel の設定表を印刷する

```sh
dnx infraspeckit@1.9.0 -- render demo/design.yaml --output demo/design.xlsx
```

`demo/design.xlsx` の印刷プレビューを開くと、リソース名 `orders-demo`、論理 ID `orders`、設定値が同じページに並びます。[複数リソースの例](docs/tutorial.md#2-設計レビュー用の資料を作る)では、同じシートの業務データと監査ログが別のページに印刷されます。1.2.0 より前の版から更新すると行番号やページ数が変わるため、固定セルを参照する集計や独自の印刷設定は見直してください。

### テスト報告書から設計項目をたどる

0.5.0 から、`test --report` に設計書と同じ `--catalog` を指定すると、項目名と元のパスを並べて確認できます。[複数リソースの例](docs/tutorial.md#3-不一致を再現する)では、「要確認」の論理 ID から「Blob の匿名アクセス」の不一致、追加確認の失敗、リソース全体の除外をたどれます。カタログを省略しても判定とエビデンス JSON は変わりません。

### 前回から変わった検査を見つける

不一致が2件のままでも、1件が解消し、別の1件が新たに失敗していることがあります。`compare-results` は、2回分の `test --evidence` と設計 YAML から、新規・継続・解消・継続合格・比較不能を区別します。1.4.0 以降では `--report` と一緒に `--catalog` を指定すると、比較 HTML にも今回の設計の項目名と元のパスが並びます。[チュートリアル](docs/tutorial.md#不一致の件数が同じときに内訳を比べる)で「HTTPS の必須化」が新しく失敗したことを確認できます。

PR には[レビューの判断表と記入例](docs/review.md#pr-review)を使えます。期待値を変えただけでもテストが合格に変わることがあります。[同じ前回から2通りを比べる演習](docs/tutorial.md#テストが合格に変わった理由を調べる)で、設計変更と不一致の解消を区別できます。

### 配列の並べ替えを検査する

API が配列を返す順番が変わる場合は、[照合するキー](docs/specification-format.md#配列のキー照合)を指定できます。[サンプル](samples/keyed-arrays.yaml)では配送先を名前で照合し、処理手順は順序も検査します。Excel・HTML の設計書とテスト仕様書で照合規則を確認できます。[保存 JSON での実行例](docs/offline-test.md#キー照合の判定)と[新旧設計の比較例](docs/review.md#配列の差分を確認する)を参照してください。

## インストール

**1.3.0 からの更新**では、設計 YAML、カタログ、保存 JSON、Azure 対応表、保存済みのテスト証跡をそのまま使えます。比較時にカタログを省略すれば従来の表示を維持できます。項目名を付けても比較 JSON と終了コードは変わりません。[1.0 から維持する互換性](docs/compatibility.md)に、維持する引数、判定規則、JSON と終了コードをまとめています。更新の影響を確かめるには、同じ設計と保存 JSON で更新前後に `infraspeckit test design.yaml --snapshot snapshot.json` を実行し、終了コードと判定を比較します。[互換性の検証範囲](docs/distribution.md#公開版との互換性)も参照してください。

以下の例では `infraspeckit` を使います。単発で実行する場合は、先頭の `infraspeckit` を `dnx infraspeckit@1.9.0 --` に置き換えてください。

### .NET Tool

.NET 10 SDK で継続して使う場合は、[NuGet.org](https://www.nuget.org/packages/infraspeckit/1.9.0) で所有者 `yomacky95` とバージョンを確認してインストールします。

```sh
dotnet tool install --global infraspeckit --version 1.9.0
infraspeckit --version
```

既にグローバルツールとして導入している場合は `dotnet tool update --global infraspeckit --version 1.9.0` を実行します。`infraspeckit --version` で `1.9.0+` に続くコミットが `e4e0de6` で始まることを確認してください。

### 単体版

単体版は .NET ランタイムを同梱しています。**正式対応は Ubuntu 24.04（glibc 2.39）の x64・Arm64** です。.NET 未導入のコンテナーでチェックサム照合、展開、実行を確認しました。Alpine Linux（musl）は対象外です。Windows・macOS の単体版は SDK のある環境で検査した参考配布です。両 OS では .NET 10 SDK があれば [Tool 版](#インストール)を推奨します。

[GitHub Releases v1.9.0](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.9.0) から OS と CPU に合う ZIP と [SHA256SUMS](https://github.com/yomacky95/infra-spec-kit/releases/download/v1.9.0/SHA256SUMS) を取得します。

| OS | Intel / AMD 64 ビット | Arm64 |
| --- | --- | --- |
| Windows | [win-x64](https://github.com/yomacky95/infra-spec-kit/releases/download/v1.9.0/infraspeckit-1.9.0-win-x64.zip) | [win-arm64](https://github.com/yomacky95/infra-spec-kit/releases/download/v1.9.0/infraspeckit-1.9.0-win-arm64.zip) |
| Ubuntu 24.04（glibc 2.39） | [linux-x64](https://github.com/yomacky95/infra-spec-kit/releases/download/v1.9.0/infraspeckit-1.9.0-linux-x64.zip) | [linux-arm64](https://github.com/yomacky95/infra-spec-kit/releases/download/v1.9.0/infraspeckit-1.9.0-linux-arm64.zip) |
| macOS | [osx-x64](https://github.com/yomacky95/infra-spec-kit/releases/download/v1.9.0/infraspeckit-1.9.0-osx-x64.zip) | [osx-arm64](https://github.com/yomacky95/infra-spec-kit/releases/download/v1.9.0/infraspeckit-1.9.0-osx-arm64.zip) |

ZIP の SHA-256 を同名の行と照合し、一致したら空のフォルダーに展開してください。Windows x64 の PowerShell では次のコマンドで確認できます。

```powershell
Get-FileHash .\infraspeckit-1.9.0-win-x64.zip -Algorithm SHA256
Select-String -Path .\SHA256SUMS -SimpleMatch 'infraspeckit-1.9.0-win-x64.zip'
```

Linux・macOS では展開先で `chmod +x ./infraspeckit` を実行します。OS のライブラリとユーザー専用の書き込み可能な展開先が必要です。SHA-256 は ZIP の一致を確認するものです。配布用のコード署名・公証は行っていません。OS が実行を止めた場合は保護機能を維持してください。[動作確認と署名の方針](docs/distribution.md#対応環境と制限)を参照してください。

展開先から次のように実行できます。Linux・macOS では先頭の `.\infraspeckit.exe` を `./infraspeckit` に置き換えます。

```powershell
.\infraspeckit.exe init --output demo
.\infraspeckit.exe validate demo/design.yaml
.\infraspeckit.exe render demo/design.yaml --format html --output demo/design.html
.\infraspeckit.exe preflight demo/design.yaml --snapshot demo/snapshot.json
.\infraspeckit.exe test demo/design.yaml --snapshot demo/snapshot.json --report demo/result.html
```

## 目的別の使い方

以下の `samples/` を使う例は、[1.9.0 のソース ZIP](https://github.com/yomacky95/infra-spec-kit/archive/refs/tags/v1.9.0.zip) を展開し、`samples` があるフォルダーで実行します。ビルドは不要です。

| やりたいこと | コマンド | 確認できること |
| --- | --- | --- |
| YAML を検証する | [validate](docs/specification-format.md) | 構造、重複キー、論理 ID、管理対象の参照 |
| 表示カタログを作る | [catalog scaffold](docs/cli-reference.md#表示カタログのひな形を生成する) | リソース型・API 版別の設定項目 |
| 既存のカタログを手直しする | [catalog plan](docs/cli-reference.md#表示カタログの編集箇所を確認する) | 追加・修正・確認が必要な箇所 |
| 表示名の付け忘れを探す | [catalog coverage](docs/cli-reference.md#表示名の不足を確認する) | 日本語名がない項目と未編集のひな形 |
| 型や社内ルールを検査する | [validate --catalog](docs/catalog-format.md) | 許容値、必須・禁止設定、カタログで検査できていない項目 |
| パラメーターシートを作る | [render](docs/cli-reference.md#excel-出力) | リソース別の設計値、API 参照、管理対象、変更履歴 |
| 設計書やテスト仕様書を作る | [render --format html / test-spec](docs/cli-reference.md#html-設計書とテスト仕様書) | 設定の意味、要件、実行前の検査内容 |
| 設計の変更箇所を確認する | [設計変更レビュー](docs/review.md#design-review) | Excel・HTML の変更一覧、表示名の編集候補、PR 用の件数 |
| 構成テストの準備を確認する | [preflight](docs/cli-reference.md#構成テストの事前検査) | 追加検査の式、保存 JSON または Azure 対応表の不備。認証・通信・値比較は行わない |
| 保存した構成を検査する | [test --snapshot](docs/offline-test.md) | オフラインでの判定、除外、入力エラー |
| Azure の構成を検査する | [test --azure](docs/azure-test.md) | 明示した対象への読み取り専用 ARM GET の結果 |
| 結果をレビューする | [test --report / --evidence](docs/review.md) | 設計項目名とパスを併記できる HTML 報告書、エビデンス JSON、設計差分 |
| 前回と今回のテストを比べる | [compare-results](docs/review.md#前回と今回のテスト結果を比較する) | 検査ごとの変化と比較できない理由をテキスト・JSON・HTML で確認 |
| 途中で直った問題が再発したかを調べる | [compare-history](docs/tutorial.md#history) | 保存 JSON による3回以上の検査を順番に比較し、区間ごとの件数を Markdown で共有 |

### 設計の変更箇所を確認する

架空のリソース `widget-one` に再試行回数を追加した例です。旧版を `--baseline` に指定し、新版の Excel と PR 用の要約を作ります。

```sh
infraspeckit render samples/widgets-retry.yaml --baseline samples/widgets.yaml --catalog samples/reviewed-catalogs --output reports/changes.xlsx
infraspeckit diff samples/widgets.yaml samples/widgets-retry.yaml --markdown reports/summary.md
```

Excel の「設計差分」で「設定へ」を選ぶと、「再試行回数」が 3 と確認できます。要約は設定の追加1件を示します。`Unregistered` と表示される2項目は日本語名があっても API 制約が未登録です。構成テストは実行しません。[表示名を補う例](docs/review.md#design-review)と[削除を含む例](docs/tutorial.md#design-review)も試せます。

### 前回の不一致が解消したかを確認する

容量の期待値が 0、保存データが 10 ならテストは不一致です。保存データが 0 に戻っても、期待値だけを 10 に変えても、次のテストは合格します。前後の設計と証跡を組にして比較すると、前者は「解消」、後者は設計が変わったため「比較不能」と判定できます。

両回の保存 JSON があれば、1.7.0 からは[比較前に判定を再現](docs/tutorial.md#replay)できます。前回の設計を取り違えて不一致を再現できない場合は、比較結果を出さずに終了コード 2 で止まります。

[2通りの変更を試す演習](docs/tutorial.md#テストが合格に変わった理由を調べる)と [PR レビューの判断表](docs/review.md#pr-review)で、比較に使うファイルと結果の読み方を確認できます。

### 途中で直った問題の再発を追う

同じ設定が初回と最終回で不一致でも、途中で一度合格していれば「解消」と「新規不一致」が別々の区間に現れます。各回の設計と証跡を古い順に[実行一覧](docs/cli-reference.md#history)にまとめて比較します。

```sh
infraspeckit compare-history runs.json --report history.html --markdown summary.md
```

HTML で明細を確認し、PR には件数と確認事項をまとめた `summary.md` を使えます。自動投稿はしません。[4回分の演習](docs/tutorial.md#history)では、配列を並べ替えたときに `--match-array-keys` で同じ要素を追い、最後に検査から除外した項目が解消に含まれないことを確認できます。

### 構成テストの前に入力を点検する

設計だけで追加検査の式を確認できます。保存データや Azure 対応表があれば、どちらか一方を指定して設計との対応も調べられます。

```sh
infraspeckit preflight samples/storage.yaml
infraspeckit preflight samples/storage.yaml --snapshot samples/offline/storage.json --format json
infraspeckit preflight samples/storage.yaml --azure samples/offline/storage.bindings.json --format json
```

3つとも `ready`（終了 0）になります。`testExecuted: false` は構成テストが未実施という意味です。Azure の例はダミーの ID を使うため、実測には使わないでください。リソースの存在・権限・GET 応答の安全性は未確認です。

### Excel と HTML を作る

```sh
infraspeckit render samples/storage.yaml --catalog samples/catalogs --output reports/storage.xlsx
infraspeckit render samples/targets.yaml --catalog samples/catalogs --format html --output reports/design.html
```

[表示カタログ](samples/catalogs/storage.catalog.yaml)を使うと、例えば `Standard_ZRS` を「標準・ゾーン冗長（ZRS）」と表示できます。カタログを省略すると API パスを項目名に使います。新しい型の基本検証・帳票・保存 JSON 比較は YAML だけで試せます。

### AI エージェントで使う

作業フォルダーで以下を実行し、Codex、Claude Code、GitHub Copilot のいずれかを選びます。設計例、検証用のサンプル、ストレージ用カタログも入るので、ソース ZIP の取得は不要です。

```sh
dnx infraspeckit@1.9.0 -- skill install
```

プロジェクトを開き直し、例えば次のように依頼します。

> 東日本のストレージアカウント1つ分のパラシを作ってください。Standard ZRS で、Blob の匿名アクセスは禁止、HTTPS は必須です。Owner タグは存在だけ確認してください。

[Skill](.agents/skills/use-infraspeckit/SKILL.md) は Azure 設計時に公式 ARM 定義の必須項目を確認し、不足や未確定の点を報告するようにしています。自動選択されない場合の呼び出し方や、非対話での導入は [CLI リファレンス](docs/cli-reference.md#プロジェクトに-skill-を導入する)を参照してください。既存の同名 Skill は上書きしません。

1.9.0 の配布物に同梱した Skill は、公開後に追記した[設計変更レビューの手順](.agents/skills/use-infraspeckit/SKILL.md#変更した設定を設計書で確認する)を含みません。必要な場合はこの手順を参照してください。導入済みの手順を更新する場合は、空のフォルダーに展開して差分を取り込んでください。

## 配布と安全な利用

- Azure 実測には単体版でも Azure CLI へのログインが必要です。秘密の実値は入力に含めず、実環境の対応ファイルと成果物は Git 管理外に置いてください。[安全な取り扱いと報告窓口](SECURITY.md)
- 開発や不具合報告は [コントリビューションガイド](CONTRIBUTING.md) を参照してください。

[構想](docs/vision.md) · [要求](docs/requirements.md) · [アーキテクチャ](docs/architecture.md) · [ロードマップ](docs/roadmap.md)

## ライセンス

InfraSpecKit は [MIT ライセンス](LICENSE)で提供します。依存パッケージにはそれぞれのライセンスが適用されます。[選定理由と再配布時の確認事項](docs/adr/0003-license.md)も参照してください。

使用しているパッケージの版と用途は[依存ライブラリ一覧](docs/dependencies.md)、著作権表示と条文は[第三者ライセンス告知](THIRD-PARTY-NOTICES.md)に掲載しています。
