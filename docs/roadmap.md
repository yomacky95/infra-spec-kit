# ロードマップ

[0.3.1](../CHANGELOG.md#031) は 2026-12-14 に公開済み。[インストール](../README.md#インストール)と[チュートリアル](tutorial.md)から試せる。受け入れ条件と進捗は [GitHub Issues](https://github.com/yomacky95/infra-spec-kit/issues) で管理する。

## 0.3.1 の実績

[PR #53](https://github.com/yomacky95/infra-spec-kit/pull/53) で、プロジェクト内にエージェント用の Skill と資料を導入する [`skill install`](cli-reference.md#プロジェクトに-skill-を導入する) を追加した。Codex、Claude Code、GitHub Copilot を選択できる。Azure の設計をレビューするときは、エージェントが公式 ARM 定義の必須項目を確認する。

## M11 — 0.3.0 の実績

[Milestone v0.3.0](https://github.com/yomacky95/infra-spec-kit/milestone/10) の全4件が完了した。独自リソースの設計から表示カタログを生成し、帳票の表示名を確認できる。

`init` で作った設計から [`catalog scaffold` でひな形を生成](cli-reference.md#表示カタログのひな形を生成する)し、`/properties/capacity` に「同時に受け付ける注文数」と名付けて Excel と HTML に表示できる。[カタログ 1.1](catalog-format.md#表示名だけで始める) では表示定義だけで帳票を作れる。[`catalog coverage`](cli-reference.md#表示名の不足を確認する) で未編集の項目や、新しく追加された項目の表示名を確認できる。

| Issue | 完了の目安 |
| --- | --- |
| [#42 表示定義だけのカタログ](https://github.com/yomacky95/infra-spec-kit/issues/42) | 既存のカタログを維持し、表示だけを定義した項目は API 検証済みに数えない |
| [#43 ひな形の生成](https://github.com/yomacky95/infra-spec-kit/issues/43) | 型・API 版ごとに共通項目をまとめる。実値を転記せず、既存ファイルを保護する |
| [#44 表示名の不足確認](https://github.com/yomacky95/infra-spec-kit/issues/44) | 設計の追加項目について、命名が必要な箇所を人と CI が確認できる |
| [#45 導入手順と配布検証](https://github.com/yomacky95/infra-spec-kit/issues/45) | .NET Tool と単体版でひな形から帳票までを試し、0.2.0 との互換性を確認する |

[注文受付の例](tutorial.md#表示カタログを生成する)と[公開版の検証記録](development-status.md)を参照。業務上の意味と制約は利用者が定義する。

## M10 — 0.2.0 の実績

[Milestone v0.2.0](https://github.com/yomacky95/infra-spec-kit/milestone/9) の全4件が完了した。CLI だけで最初の構成テストを始められる。配列の照合では、設計者が指定したキーで同じ要素を追跡できる。[公開結果](development-status.md)を参照。

| 順序 | Issue | 完了の目安 |
| --- | --- | --- |
| 1 | [#31 初期ファイルの生成](https://github.com/yomacky95/infra-spec-kit/issues/31) | 空のディレクトリで `init` が匿名の設計 YAML と保存 JSON を生成し、ソースやクラウド認証なしで合格と不一致を再現できる。既存ファイルは保護する |
| 2 | [#32 配列のキー照合](https://github.com/yomacky95/infra-spec-kit/issues/32) | YAML で指定した配列だけキーで照合する。キーの重複や欠落は診断し、未指定の配列は従来の順序で比較する |
| 3 | [#33 設計差分と帳票](https://github.com/yomacky95/infra-spec-kit/issues/33) | #32 の規則を帳票で確認できる。`diff` と `test --baseline` の設計差分は一致し、照合キーの実値を差分や判定に出さない |
| 4 | [#34 互換性と配布検証](https://github.com/yomacky95/infra-spec-kit/issues/34) | #31〜#33 を両配布形式で検証し、旧形式の診断・判定・終了コードと6環境の確認結果を記録する |

例えば、名前で識別するルールの配列で順番だけが変わった場合、キー照合を指定すれば合格になる。一方、実行順に意味がある配列では引き続き順序を検査する。

設計形式 1.0 / 1.1 の既存入力を維持する。特定のリソース型の追加は [外部 YAML](adr/0004-resource-agnostic-engine.md) で扱う。クラウドへの書き込みや新しい実測プロバイダーの追加は範囲外とした。

## 0.1.0 までの実績

| Milestone | 到達点 | Issue |
| --- | --- | --- |
| [M1](https://github.com/yomacky95/infra-spec-kit/milestone/1) | YAML 構造検証と CI | [#1 開発基盤](https://github.com/yomacky95/infra-spec-kit/issues/1)、[#2 YAML](https://github.com/yomacky95/infra-spec-kit/issues/2)、[#3 validate](https://github.com/yomacky95/infra-spec-kit/issues/3) |
| [M2](https://github.com/yomacky95/infra-spec-kit/milestone/2) | 任意の外部カタログと検証 | [#4 カタログ読み込み](https://github.com/yomacky95/infra-spec-kit/issues/4)、[#5 検証範囲とポリシー](https://github.com/yomacky95/infra-spec-kit/issues/5) |
| [M3](https://github.com/yomacky95/infra-spec-kit/milestone/3) | 汎用 Excel 出力と機能 MVP | [#6 Excel](https://github.com/yomacky95/infra-spec-kit/issues/6)、[#19 管理対象](https://github.com/yomacky95/infra-spec-kit/issues/19)、[#21 変更履歴](https://github.com/yomacky95/infra-spec-kit/issues/21)、[#7 受け入れ検証](https://github.com/yomacky95/infra-spec-kit/issues/7) |
| [M4](https://github.com/yomacky95/infra-spec-kit/milestone/4) | CLI 配布と 0.1.0 公開準備 | [#8 .NET Tool](https://github.com/yomacky95/infra-spec-kit/issues/8)、[#9 単体実行](https://github.com/yomacky95/infra-spec-kit/issues/9)、[#10 配布候補生成](https://github.com/yomacky95/infra-spec-kit/issues/10) |
| [M5](https://github.com/yomacky95/infra-spec-kit/milestone/5) | HTML 設計書とテスト仕様書 | [#11 HTML とテスト仕様書](https://github.com/yomacky95/infra-spec-kit/issues/11) |
| [M6](https://github.com/yomacky95/infra-spec-kit/milestone/6) | 汎用 JSON 比較とオフライン構成テスト | [#12 保存 JSON 比較](https://github.com/yomacky95/infra-spec-kit/issues/12) |
| [M7](https://github.com/yomacky95/infra-spec-kit/milestone/7) | 読み取り専用の Azure 実測取得 | [#13 ARM GET](https://github.com/yomacky95/infra-spec-kit/issues/13) |
| [M8](https://github.com/yomacky95/infra-spec-kit/milestone/8) | テスト報告書・差分・エビデンス | [#14 報告書と差分](https://github.com/yomacky95/infra-spec-kit/issues/14) |
| M9 | [OSS 初公開とリリース自動化](release.md) | [#10](https://github.com/yomacky95/infra-spec-kit/issues/10) の後続。[公開版 v0.1.0](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.1.0) |

## OSS 公開の目標

[タグからのリリース手順](tag-release.md)に従い、同じコミットの CLI を .NET Tool と自己完結型の単体版として配布し、両方で同じ判定を得られるようにする。[配布検査](distribution.md)と[開発記録](development-status.md)に検証範囲と未確認事項を残す。
