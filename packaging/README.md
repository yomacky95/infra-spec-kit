# InfraSpecKit

設計 YAML をローカルで検証し、Excel パラメーターシート、HTML 設計書とテスト仕様書を生成します。保存済み JSON との比較にも対応します。これらの操作には Excel やクラウドの認証情報は不要です。

[Azure 実測](https://github.com/yomacky95/infra-spec-kit/blob/main/docs/azure-test.md)は `test --azure` でローカル対応ファイルを明示した場合に限ります。この機能には Azure CLI のログインが必要です。実環境の変更は行いません。

## [NuGet.org 版 0.2.0](https://www.nuget.org/packages/infraspeckit/0.2.0)

NuGet.org に 0.2.0 が掲載された後、公開元とバージョンを確認してから、.NET 10 SDK のある環境で実行します。単発で使う場合は次のコマンドを使います。

```sh
dnx infraspeckit@0.2.0 -- --help
```

継続して使う場合はグローバルツールとしてインストールできます。

```sh
dotnet tool install --global infraspeckit --version 0.2.0
infraspeckit --help
```

## ローカル配布物の実行方法

- .NET Tool 版は .NET 10 SDK を使います。取得した nupkg があるディレクトリで次を実行します。指定したローカルフィードだけを参照します。

```sh
dnx infraspeckit@0.2.0 --source . -- --help
dotnet tool install --global infraspeckit --version 0.2.0 --source .
```

- 単体版は OS と CPU に対応する ZIP の SHA-256 を照合し、空のフォルダーに展開します。Windows では以下のコマンド名を `.\infraspeckit.exe` に、Linux と macOS では `chmod +x ./infraspeckit` を実行したうえで `./infraspeckit` に読み替えます。実行時に同梱ライブラリをユーザー専用の書き込み可能な領域に展開します。OS のネイティブ依存が必要です。0.2.0 の単体版には配布用のコード署名・公証を施していません。

## CLI でサンプルを生成する

次の手順で架空のリソースを検査できます。出力先には新規または空のフォルダーを指定してください。0.1.0 を使う場合は次の最小例に進んでください。

```sh
infraspeckit init --output demo
infraspeckit validate demo/design.yaml
infraspeckit render demo/design.yaml --format html --output demo/design.html
infraspeckit test demo/design.yaml --snapshot demo/snapshot.json
```

設計 1.0 / 1.1 は引き続き利用できます。順序が変わる配列には任意の [照合キー](https://github.com/yomacky95/infra-spec-kit/blob/v0.2.0/docs/specification-format.md#配列のキー照合) を指定できます。指定しない場合は従来どおり順序も検査します。

## 最小例

以下を UTF-8 で `design.yaml` に保存します。識別子は架空です。

```yaml
version: "1.0"
metadata: {project: Demo, environment: test}
target: {provider: azure, subscriptionId: example, resourceGroup: rg-demo}
resources:
  - id: store
    name: demo
    type: Microsoft.Storage/storageAccounts
    apiVersion: "2025-08-01"
    expected: {location: japaneast}
```

```sh
infraspeckit validate design.yaml --format json
infraspeckit render design.yaml --output design.xlsx
infraspeckit render design.yaml --format html --output design.html
infraspeckit render design.yaml --format test-spec --output tests.html
```

検証成功は終了コード 0、設計エラーは 1、ファイルや実行上の失敗は 2 です。既存ファイルは上書きしません。外部定義を使う場合は `--catalog <path>` を指定します。マスキングは完全ではありません。秘密の実値を入力しないでください。

上記の例では `{"resources":{"store":{"location":"japaneast"}}}` を UTF-8 の `demo.json` として保存すると、次のコマンドで比較できます。全件合格は終了コード 0、差異や除外は 1、入力不備や評価エラーは 2 です。

```sh
infraspeckit test design.yaml --snapshot demo.json --format json
infraspeckit test design.yaml --snapshot demo.json --report review.html --evidence evidence.json
```

旧版を `before.yaml` として用意すると、`infraspeckit diff before.yaml design.yaml --report diff.html` で設計変更を確認できます。報告書とエビデンスには設定値や応答本文を出力しません。

[プロジェクトと使用例](https://github.com/yomacky95/infra-spec-kit) · [CLI](https://github.com/yomacky95/infra-spec-kit/blob/main/docs/cli-reference.md)

本体の MIT ライセンスは LICENSE、依存ライブラリの告知は THIRD-PARTY-NOTICES.md を参照してください。単体版には DOTNET-LICENSE.txt と DOTNET-THIRD-PARTY-NOTICES.txt も同梱します。
