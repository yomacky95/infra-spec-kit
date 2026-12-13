# ロードマップ

[GitHub Issues](https://github.com/yomacky95/infra-spec-kit/issues) で受け入れ条件と進捗を管理する。M4 の[非公開の配布候補生成・検査](distribution.md)を追加した。正式な対応範囲と公開判断は[開発記録](development-status.md)の未確認事項を含めて決定する。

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
| M9 | [OSS 初公開とリリース自動化](release.md) | [#10 配布候補の生成と検証](https://github.com/yomacky95/infra-spec-kit/issues/10) の後続。公開は別途承認 |

## 実装の順序

- M2 では、カタログを指定しない既存の利用方法を維持する。架空の型と Storage Account を同じ処理で扱う。新しい型への対応は原則としてデータの追加で行う。
- M3 で構造検証から Excel 出力までの機能 MVP を完成させる。未定義のプロパティも帳票に残し、表示名がなければパスを使う。
- M4 で同一 CLI から .NET Tool と OS・CPU 別の自己完結型単一ファイルを作り、配布経路ごとに実行を確認する。
- M5〜M8 は公開判断と独立して、[HTML 文書生成](cli-reference.md#html-設計書とテスト仕様書)、オフライン比較、実測取得、報告の順に進める。実測データの取得に先立ち、保存済み JSON で比較規則を確定する。

## OSS 公開の目標

M1〜M8 はマージ済み。初公開準備では [初回の操作](tutorial.md)、[AI エージェントによる利用](../.agents/skills/use-infraspeckit/SKILL.md)、[配布物と履歴の検査](distribution.md#公開前の確認) を確認する。残っている確認事項は [開発状況](development-status.md) を参照する。

初公開の準備中は Private で開発する。0.1.0 の初公開前に README の再現性、実際の同梱物とライセンス、脆弱性の報告窓口を確認する。Git の全履歴、Issues、PR、Actions のログと成果物も機密情報の検査対象とする。

M4 の完了は公開判断の材料となる。Public 化、NuGet.org へのパッケージ送信、GitHub Releases の公開はそれぞれ所有者の明示承認を得て行う。
