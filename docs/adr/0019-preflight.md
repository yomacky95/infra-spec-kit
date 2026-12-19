# ADR 0019 — 構成テストの事前検査を独立した操作にする

採用。2026-12-19。[Issue #57](https://github.com/yomacky95/infra-spec-kit/issues/57)

## 背景

設計のスキーマは追加検査の式に `$` で始まる文字列を許容する。[構成テスト](0010-offline-test.md)は JSONPath の一部だけを実行するため、`validate` を通った式でも実測後に未対応と判明することがある。既存の設計書生成やテスト結果に影響を与えずに、設計時に確認できる操作が必要になった。

## 決定

- [preflight](../cli-reference.md#構成テストの事前検査) はローカルの設計だけで実行できる。Core で `test` と同じ `ResourceTest.Prepare` を使い、基本検証が成功した場合だけ `ResourceComparison.ParseAssertionPath` で全式を記載順に解析する。対応セレクター、長さ、段数の規則を一か所に置く。評価、値比較、認証、通信は行わない。
- [専用の JSON](../../schemas/preflight.schema.json) とテキストに検査範囲、構成テスト未実施、解析件数と診断を出す。診断にはコード、位置情報、スキーマで決まる必須項目または追加検査の位置だけを使う。入力値・任意のキー・式・例外原文は返さない。
- 指定した範囲に問題がなければ終了 0、設計不備や未対応の式は 1、読込や実行の失敗は 2。引数エラーは既存 CLI と同様に終了 2 で使い方だけを標準エラーに出す。`validate` と `test` の判定や出力形式は変更しない。

## 後続の拡張

[保存 JSON](https://github.com/yomacky95/infra-spec-kit/issues/58) と [Azure 対応表](https://github.com/yomacky95/infra-spec-kit/issues/59)の検査を追加する際は、`--snapshot` と `--azure` を任意かつ排他にする。両方の指定は引数エラーとする。現在はどちらの指定も受け付けない。

指定した入力に応じて検査範囲と診断をスキーマに追加する。対応の不備と意図した除外を区別し、いずれも終了 1 とする。保存データの値の違いは事前検査の成否に影響しない。Azure 固有の照合は CLI 側に保ち、正常な対応表でも認証や ARM GET に進まない。
