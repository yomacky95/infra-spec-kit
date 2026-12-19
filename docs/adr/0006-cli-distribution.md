# ADR 0006 — .NET Tool と自己完結型単一ファイルの配布

採用。2026-12-12。2026-12-13 に[候補生成と配布形式別の検査](../distribution.md)を実装。同日に [0.1.0 を公開](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.1.0)。

## 決定

同じ CLI プロジェクトとバージョンから次の二形式を作る。引数、埋め込みスキーマ、JSON 診断、終了コードを共通にする。利用者の外部カタログは実行ファイルとは別に更新できるようにする。

| 利用環境 | 配布候補 | 動作確認 |
| --- | --- | --- |
| .NET 10 SDK がある | NuGet.org の .NET Tool | [dnx](https://learn.microsoft.com/dotnet/core/tools/dotnet-tool-exec) での単発実行と [グローバルインストール](https://learn.microsoft.com/dotnet/core/tools/dotnet-tool-install) を検証 |
| .NET がない | GitHub Releases の自己完結型単一ファイル | 対象 OS と CPU に合うバイナリを .NET 未導入環境で実行 |

NuGet のパッケージ ID とコマンド名は `infraspeckit`。公開前はローカルフィードでテストする。以下は 0.1.0 の実行例。サンプルの準備と単体版の手順は [README](../../README.md) を参照。

```sh
dnx infraspeckit@0.1.0 -- validate samples/storage.yaml --format json
dotnet tool install --global infraspeckit --version 0.1.0
infraspeckit validate samples/storage.yaml --format json
```

## 対象と保守

[単一ファイル配布](https://learn.microsoft.com/dotnet/core/deploying/single-file/overview)では OS と CPU ごとにビルドする。候補は `win-x64`、`win-arm64`、`linux-x64`、`linux-arm64`、`osx-x64`、`osx-arm64`。サポートを表明するのは対象環境で検証できたものに限る。

`--self-contained true` と `PublishSingleFile=true` を組み合わせる。ネイティブライブラリも一つにまとめる場合は `IncludeNativeLibrariesForSelfExtract=true` とし、展開先の権限と OS 側の依存を確認する。ランタイム同梱に伴うサイズ増加と、[ランタイム更新時の再ビルド・再配布](https://learn.microsoft.com/dotnet/core/deploying/#self-contained-deployment)を受け入れる。

## M4 の公開判定

- GitHub Actions で同一ソースから配布候補とチェックサムを作る。正常・不正・読み込み失敗を各形式で試し、ソースツリー外でもスキーマが使えること、JSON と終了コードが一致することを確認する。
- README、ライセンス、[第三者告知](../../THIRD-PARTY-NOTICES.md)を実際の同梱物に合わせる。自己完結型については .NET ランタイムも確認する。
- 成果物の生成と公開を分離する。リポジトリの Public 化、NuGet.org への送信、GitHub Releases の公開は所有者の明示承認を得て実施する。

## 1.0 の対応方針（2026-12-20）

6環境への配布と Tool 版との照合は継続する。単体版の正式対応には SDK のあるホストでの照合に加え、対象 CPU の .NET 未導入環境で ZIP の検証・展開から一連の操作が成功した記録を求める。現時点の候補は Ubuntu 24.04 x64・Arm64 に限る。Windows と macOS は参考配布とする。

発行者証明書や鍵の管理、署名後の検証工程を整備するまでは配布用コード署名・公証を行わない。[環境別の判断と署名の扱い](../distribution.md#対応候補と制限)を公開前に再確認する。
