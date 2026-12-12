# InfraSpecKit

**Define once. Validate, document, and verify.**

YAML を正本にインフラ設計を検証し、Excel パラメーターシートを生成する CLI。0.1.0 開発版では Azure のリソース種別を事前登録せずに、ローカルで YAML の基本構造とリソース ID の重複を検査できます。外部カタログを指定すると、設計値と組織ルールも検証できます。実環境との比較は今後の予定です。

現在はソースから実行できます。[配布計画](docs/adr/0006-cli-distribution.md)では、.NET Tool による単発実行（`dnx`）とグローバルインストール、.NET 未導入環境向けの自己完結型単一ファイルを予定しています。正式なパッケージは未公開です。

## 動作確認

[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) を用意し、ルートで実行します。初回の復元には NuGet への接続が必要です。Azure の資格情報は使いません。

```sh
dotnet restore
dotnet build
dotnet test
dotnet run --project src/InfraSpecKit.Cli --no-build -- validate samples/storage.yaml
dotnet run --project src/InfraSpecKit.Cli --no-build -- validate samples/storage.yaml --format json
```

正常例では終了コード 0 と `{"valid":true,"diagnostics":[]}` が得られます。次の例は意図的に version を数値で指定しています。終了コード 1 と /version の型エラー ISK203 を確認できます。

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- validate samples/invalid.yaml --format json
```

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
