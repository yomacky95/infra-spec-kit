# 機能 MVP の受け入れ検査

[Issue #7](https://github.com/yomacky95/infra-spec-kit/issues/7) の対象は、ソースからビルドした CLI で設計の検証と Excel 生成を再現できること。Azure 認証や Excel は不要。初回は .NET 10 SDK とパッケージ復元用の通信が必要になる。

## 再現方法

新しいチェックアウトのルートで実行する。

```sh
dotnet restore
dotnet build --no-restore --configuration Release
dotnet test --no-build --configuration Release
```

[CI](../.github/workflows/ci.yml) では、上記に加えて NuGet 台帳と書式を検査し、[README](../README.md) の CLI 実行例をリポジトリのルートでも試す。生成先は毎回新しいパスを使う。

## 確認する契約

[受け入れテスト](../tests/InfraSpecKit.Tests/MvpAcceptanceTests.cs)はケースごとに空の一時フォルダーを作り、別プロセスで `validate --format json` と `render --json` を実行する。両者の診断を[スキーマ](../schemas/diagnostics.schema.json)で検査し、終了コードと結果の一致を確認する。

| 入力 | カタログ | 期待する結果 |
| --- | --- | --- |
| storage.yaml | なし・あり | 終了 0。設定表で API パスまたは日本語の冗長化方式を確認 |
| widgets.yaml | なし・あり | 終了 0。架空の型でも 0 を保持し、表示定義があれば「容量」を表示 |
| targets.yaml、mixed-targets.yaml | あり | 終了 0。管理対象一覧でグループとリージョンを確認 |
| change-history.yaml | あり | 終了 0。変更履歴の先頭が設計書の版 1.3 |
| invalid.yaml | なし | 終了 1、ISK203 |
| widgets.yaml | invalid-catalog.yaml | 終了 1、ISK301 |
| invalid-policy.yaml | あり | 終了 1、ISK405 |
| widgets.yaml | 存在しないパス | 終了 2、ISK001 |

成功時は生成したブックを読み戻し、失敗時は作業フォルダーに出力が残らないことを確認する。

## M4 への引き継ぎ

- .NET Tool と自己完結型単一ファイルでは、上記の入力・出力・終了コードの組み合わせを再利用する。起動方法、同梱ファイル、ライセンス、対象 OS ごとの動作は配布物で別途検証する。
- 自動検査は Excel のセルやブック構造を対象とする。フォント、印刷時の改ページ、各プレビューアの見た目は保証しない。
- 部分カタログに未登録の項目は表示と報告まで。API の全仕様、実環境の構成、クラウド認証は検査しない。マスキングの制限は [CLI リファレンス](cli-reference.md#機密情報の扱い) を参照。
