# InfraSpecKit

**Define once. Validate, document, and verify.**

YAML を正本にインフラ設計を検証し、Excel パラメーターシート、HTML 設計書とテスト仕様書を生成する CLI。0.1.0 開発版では、リソース種別の事前登録なしで YAML の基本構造とリソース ID の重複を検査し、保存済み JSON と設計値を比較できます。外部カタログを指定すると、設計値と組織ルールも検証できます。`test --azure` を明示すると、指定した Azure リソースを読み取り専用で確認できます。

ソースからの実行に加え、[配布候補の作成と検査](docs/distribution.md)に対応しています。NuGet.org や GitHub Releases への正式公開はまだ行っていません。

## 配布候補を使う

.NET 10 SDK があれば、ローカルフィードから単発実行または継続利用できます。以下はリポジトリのルートで、検査済みの nupkg を `artifacts/candidates` に置いた場合の例です。

```sh
dnx infraspeckit@0.1.0 --source ./artifacts/candidates -- validate samples/storage.yaml --format json
dotnet tool install --global infraspeckit --version 0.1.0 --source ./artifacts/candidates
infraspeckit render samples/targets.yaml --catalog samples/catalogs --output reports/installed.xlsx
```

.NET を導入しない場合は、OS と CPU に合う ZIP の SHA-256 を照合して展開します。Windows では `.\infraspeckit.exe --help`、Linux と macOS では `chmod +x ./infraspeckit` の後に `./infraspeckit --help` を実行します。[同梱 README](packaging/README.md) に単体で試せる設計例を載せています。利用環境ごとの確認範囲と署名・展開の制約は[配布手順](docs/distribution.md)を参照してください。

## 動作確認

[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) を用意し、ルートで実行します。初回の復元には NuGet への接続が必要です。Azure の資格情報は使いません。

```sh
dotnet restore
dotnet build
dotnet test
dotnet run --project src/InfraSpecKit.Cli --no-build -- validate samples/storage.yaml
dotnet run --project src/InfraSpecKit.Cli --no-build -- validate samples/storage.yaml --format json
```

`dotnet test` には、空の作業ディレクトリで CLI を起動し、検証、診断 JSON、Excel の主要セルまで確認する[受け入れテスト](docs/mvp-acceptance.md)も含まれます。

正常例では終了コード 0 と `{"valid":true,"diagnostics":[]}` が得られます。次の例は意図的に version を数値で指定しています。終了コード 1 と /version の型エラー ISK203 を確認できます。

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- validate samples/invalid.yaml --format json
```

## 保存した JSON と設計を比較する

次の例ではクラウドに接続せず、[Storage Account の設計](samples/storage.yaml)と[匿名の応答例](samples/offline/storage.json)を比較します。7項目の設計値と管理担当者タグの存在確認が合格します。

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- test samples/storage.yaml --snapshot samples/offline/storage.json
```

複数リソースで差異がある場合の例です。設定の不一致とタグの欠落を検出し、結果は PASS 6件、FAIL 2件、SKIP 1件、終了コードは 1 です。

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- test samples/targets.yaml --snapshot samples/offline/targets-drift.json --format json
```

保存データの `resources` は、設計の論理 ID をキー、応答オブジェクトを値とします。自分のデータには Git の対象外の `snapshots/` を利用し、機密情報を含めないでください。[入力形式と判定規則](docs/offline-test.md)を参照してください。

## Azure から読み取って比較する

実測時だけ Azure CLI のログインが必要です。[Azure 構成テストの手順](docs/azure-test.md)に従い、各論理 ID に対する完全な ARM リソース ID と承認した API 版を `azure.local.json` に記入します。対象 API の GET が秘密を返さないことを事前に確認してください。

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- test design.local.yaml --azure azure.local.json --format json
```

パブリッククラウドのリソースグループ直下にあるリソースが対象です。取得失敗は ERROR（終了コード 2）です。応答は保存しません。`--snapshot` との同時指定はできません。

## 設計の変更とテスト結果をレビューする

旧版と新版を比較するには `diff` を使います。`test` に `--baseline` を付けると、設計の変更と新版のテスト結果を同じ報告書で確認できます。次の2番目の例は不一致2件と未検証1件があるため終了コード 1 になります。

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- diff samples/change-history.yaml samples/targets.yaml --report reports/diff.html
dotnet run --project src/InfraSpecKit.Cli --no-build -- test samples/targets.yaml --snapshot samples/offline/targets-drift.json --baseline samples/change-history.yaml --report reports/review.html --evidence reports/evidence.json
```

HTML の「要確認」から、対象のリソースと理由、要件 ID をたどれます。JSON には設計差分と同じ実行の判定を収録し、設定値や応答本文を含めません。[Azure での使い方とエビデンスの読み方](docs/review.md)も参照してください。

## HTML 設計書とテスト仕様書を作る

[販売管理システムの例](samples/targets.yaml)から、ブラウザーでオフライン閲覧できる文書を作ります。出力先には新しいファイル名を指定してください。

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- render samples/targets.yaml --format html --catalog samples/catalogs --output reports/design.html
dotnet run --project src/InfraSpecKit.Cli --no-build -- render samples/targets.yaml --format test-spec --catalog samples/catalogs --output reports/tests.html
```

「要件対応表」の `SEC-001` から業務データと監査ログの各リソースへ移動できます。設計書では設定の意味と理由、テスト仕様書では同じパスの期待値・型・確認条件と、管理担当者タグの存在確認を読めます。テストは実行しません。

`--catalog samples/catalogs` を省いても生成できます。表示名がない項目はパスで識別します。[出力内容と制限](docs/cli-reference.md#html-設計書とテスト仕様書)も参照してください。

## Excel パラメーターシートを作る

検証に成功すると、設計概要・種別ごとの設定表・API 参照を含む Excel ファイルを生成します。Excel のインストールは不要です。

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- render samples/widgets.yaml --format xlsx --output reports/widgets.xlsx
dotnet run --project src/InfraSpecKit.Cli --no-build -- render samples/storage.yaml --catalog samples/catalogs --output reports/storage.xlsx
```

1つ目はカタログを使わず、設定項目名に API パスを表示します。2つ目は「ストレージ アカウント」で7項目の設計値と意味を確認できます。たとえば性能と冗長性は「標準・ゾーン冗長（ZRS）」と表示され、元の値 `Standard_ZRS` は「API参照」で確認できます。[表示名・表示値の定義](docs/catalog-format.md#設定表の表示)は YAML で変更できます。

既存ファイルは上書きしないので、再実行時は別の出力名を指定してください。

### 複数のサブスクリプションやリソースグループをまとめる

[設計 1.1 の例](samples/targets.yaml)は、2つの Azure サブスクリプションにまたがる3つの管理対象を定義します。リソースごとに `target` で所属先を指定します。従来の 1.0 はそのまま使えます。

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- validate samples/targets.yaml --providers providers
dotnet run --project src/InfraSpecKit.Cli --no-build -- render samples/targets.yaml --catalog samples/catalogs --output reports/targets.xlsx
```

「管理対象一覧」でサブスクリプション名とリソースグループを確認できます。「リソース一覧」で種別を選ぶと、各リソースの設定表へ移動します。実 ID は既定で非表示です。[管理対象の仕様](docs/specification-format.md)と[表示設定](docs/cli-reference.md#管理対象の表示)を参照してください。

秘密の実値は YAML に記載しないでください。一般的な機密キーに加えて、独自の機密項目にはカタログで `sensitive: true` を指定できます。[マスキングの範囲と制限](docs/cli-reference.md#機密情報の扱い)を参照してください。

### 変更履歴を残す

設計 YAML のルートに任意の `changeHistory` を追加します。変更日と概要だけでも記録できます。詳しい経緯は `details` に複数行で書けます。

```yaml
changeHistory:
  - date: 2026-12-13
    revision: "1.3"
    author: 基盤チーム
    summary: 監査ログの通信要件を更新
    details: |-
      HTTPS を必須とし、最小 TLS バージョンを 1.2 に設定した。
      移行時はログ収集と復旧用の読み出しを確認する。
```

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- render samples/change-history.yaml --catalog samples/catalogs --output reports/change-history.xlsx
```

[サンプル](samples/change-history.yaml)の「変更履歴」シートでは新しい日付から順に表示します。「詳細へ」で長文を読み、「一覧へ」で元の行に戻れます。Git のコミットや実環境の差分は自動取得しません。

## 外部カタログを試す

任意のリソース型に対して YAML で部分定義を追加できます。`--catalog` を指定すると、型・許容値・必須項目・禁止値を検査します。未登録パスは一覧に示し、`--strict` の指定時にエラーとします。

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- validate samples/widgets.yaml --catalog samples/catalogs --format json
dotnet run --project src/InfraSpecKit.Cli --no-build -- validate samples/storage.yaml --catalog samples/catalogs/storage.catalog.yaml --catalog-version 2026.12
dotnet run --project src/InfraSpecKit.Cli --no-build -- validate samples/widgets-strict.yaml --catalog samples/catalogs --strict
```

最初の例の `featureEnabled` は未登録です。同じ例に `--strict` を追加すると ISK406 で終了します。次の例は API が許可した値を組織のポリシーが禁止しているため、部分検証でも ISK405（終了コード 1）になります。

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- validate samples/invalid-policy.yaml --catalog samples/catalogs
```

[構想](docs/vision.md) · [要求](docs/requirements.md) · [仕様](docs/specification-format.md) · [CLI](docs/cli-reference.md) · [構成](docs/architecture.md) · [カタログ](docs/catalog-format.md) · [計画](docs/roadmap.md) · [進捗](docs/development-status.md)

## ライセンス

InfraSpecKit は [MIT ライセンス](LICENSE)で提供します。依存パッケージにはそれぞれのライセンスが適用されます。[選定理由と再配布時の確認事項](docs/adr/0003-license.md)も参照してください。

使用しているパッケージの版と用途は[依存ライブラリ一覧](docs/dependencies.md)、著作権表示と条文は[第三者ライセンス告知](THIRD-PARTY-NOTICES.md)に掲載しています。
