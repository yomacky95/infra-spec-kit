# InfraSpecKit

**Define once. Validate, document, and verify.**

YAML を正本にインフラ設計を検証する CLI。0.1.0 開発版ではローカルの構造検証が利用できます。Azure 固有の値の検証、Excel 生成、実環境との比較は今後の予定です。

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

[構想](docs/vision.md) · [要求](docs/requirements.md) · [仕様](docs/specification-format.md) · [CLI](docs/cli-reference.md) · [構成](docs/architecture.md) · [カタログ案](docs/catalog-format.md) · [計画](docs/roadmap.md) · [進捗](docs/development-status.md)

## ライセンス

InfraSpecKit は [MIT ライセンス](LICENSE)で提供します。依存パッケージにはそれぞれのライセンスが適用されます。[選定理由と再配布時の確認事項](docs/adr/0003-license.md)も参照してください。

使用しているパッケージの版と用途は[依存ライブラリ一覧](docs/dependencies.md)、著作権表示と条文は[第三者ライセンス告知](THIRD-PARTY-NOTICES.md)に掲載しています。
