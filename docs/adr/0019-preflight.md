# ADR 0019 — 構成テストの事前検査を独立した操作にする

採用。2026-12-19。[Issue #57](https://github.com/yomacky95/infra-spec-kit/issues/57)

## 背景

設計のスキーマは追加検査の式に `$` で始まる文字列を許容する。[構成テスト](0010-offline-test.md)は JSONPath の一部だけを実行するため、`validate` を通った式でも実測後に未対応と判明することがある。既存の設計書生成やテスト結果に影響を与えずに、設計時に確認できる操作が必要になった。

## 決定

- [preflight](../cli-reference.md#構成テストの事前検査) はローカルの設計だけで実行できる。Core で `test` と同じ `ResourceTest.Prepare` を使い、基本検証が成功した場合だけ `ResourceComparison.ParseAssertionPath` で全式を記載順に解析する。対応セレクター、長さ、段数の規則を一か所に置く。評価、値比較、認証、通信は行わない。
- [専用の JSON](../../schemas/preflight.schema.json) とテキストに検査範囲、構成テスト未実施、解析件数と診断を出す。診断にはコード、位置情報、スキーマで決まる必須項目または追加検査の位置だけを使う。入力値・任意のキー・式・例外原文は返さない。
- 指定した範囲に問題がなければ終了 0、設計不備や未対応の式は 1、読込や実行の失敗は 2。引数エラーは既存 CLI と同様に終了 2 で使い方だけを標準エラーに出す。`validate` と `test` の判定や出力形式は変更しない。

## 保存 JSON の指定（2026-12-20）

[Issue #58](https://github.com/yomacky95/infra-spec-kit/issues/58) で `--snapshot` を追加した。設計だけの検査も引き続き利用できる。

- `StrictJson` で受理した文書だけを `SnapshotBindings` で設計順に対応付ける。厳密な解析に失敗したときだけ、重複キーを許すと解析できるかを調べて原因を区別する。その文書は直ちに破棄し、入力を含み得る例外文は使わない。
- `preflight` は対応だけを調べる。設計上の対象は配列の添字で示す。意図した除外だけなら `incomplete`、不備もあれば `invalid` とし、どちらも終了 1。値の相違は成否に影響しない。
- `test` は同じ対応を使い、入力全体の不備は従来どおり `invalidSnapshot` とする。応答の不足や型違反はリソースごとの ERROR、明示的な除外は SKIP として扱い、他の応答は比較する。

## Azure 対応表の指定（2026-12-20）

[Issue #59](https://github.com/yomacky95/infra-spec-kit/issues/59) で [`preflight --azure`](../azure-test.md#対応表のオフライン検査) を追加した。`--snapshot` と `--azure` は任意かつ排他。両方の指定はファイルを読む前に引数エラーとする。

- Core は設計の基本検証と式の解析結果、検証済みの対象を返す。CLI の `ArmBindings` が [ARM GET の送信前の照合](0011-arm-get.md)を両コマンドで共有する。Core に Azure の型や認証依存を追加しない。
- 事前検査はローカル照合で完結する。実測処理を呼び出す経路を持たず、対応表が有効でも Azure CLI の起動、認証、通信、値比較を行わない。存在・権限・GET 応答の安全性は未確認としてテキストと JSON に明記する。
- 事前検査では対象の添字と定型の理由だけを報告する。`test --azure` は全件の対応が有効な場合だけ認証に進み、対応の不備は従来どおり `invalidBindings` を返す。
