# ロードマップ

[0.1.0](../CHANGELOG.md#010) は 2026-12-13 に公開済み。[インストール](../README.md#インストール)と[チュートリアル](tutorial.md)から試せる。受け入れ条件と進捗は [GitHub Issues](https://github.com/yomacky95/infra-spec-kit/issues) で管理する。

## M10 — 0.2.0 配布候補

[Milestone v0.2.0](https://github.com/yomacky95/infra-spec-kit/milestone/9) で、最初の構成テストを CLI だけで始められるようにした。API が返す配列の順序が変わっても、設計者が指定したキーで同じ要素を追跡できる。以下は未リリースで、0.1.0 には含まれない。[配布候補の検証結果](development-status.md)を参照。

| 順序 | Issue | 完了の目安 |
| --- | --- | --- |
| 1 | [#31 初期ファイルの生成](https://github.com/yomacky95/infra-spec-kit/issues/31) | 空のディレクトリで `init` が匿名の設計 YAML と保存 JSON を生成し、ソースやクラウド認証なしで合格と不一致を再現できる。既存ファイルは保護する |
| 2 | [#32 配列のキー照合](https://github.com/yomacky95/infra-spec-kit/issues/32) | YAML で指定した配列だけキーで照合する。キーの重複や欠落は診断し、未指定の配列は従来の順序で比較する |
| 3 | [#33 設計差分と帳票](https://github.com/yomacky95/infra-spec-kit/issues/33) | #32 の規則を帳票で確認できる。`diff` と `test --baseline` の設計差分は一致し、照合キーの実値を差分や判定に出さない |
| 4 | [#34 互換性と配布検証](https://github.com/yomacky95/infra-spec-kit/issues/34) | #31〜#33 を両配布形式で検証し、旧形式の診断・判定・終了コードと6環境の確認結果を記録する |

例えば、名前で識別するルールの配列で順番だけが変わった場合、キー照合を指定すれば合格になる。一方、実行順に意味がある配列では引き続き順序を検査する。

設計形式 1.0 / 1.1 の既存入力を維持する。特定のリソース型の追加は [外部 YAML](adr/0004-resource-agnostic-engine.md) で扱う。クラウドへの書き込みや新しい実測プロバイダーの追加は今回の範囲外とする。公開日は未定。タグ作成と各配布先への公開は[検証・承認](tag-release.md)を経て個別に行う。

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

同じコミットの CLI を .NET Tool と自己完結型の単体版として配布し、両方で同じ判定を得られるようにする。[配布検査](distribution.md)と[開発記録](development-status.md)に検証範囲と未確認事項を残す。
