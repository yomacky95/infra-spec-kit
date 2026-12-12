# ADR 0003 — InfraSpecKit のライセンス

採用。2026-12-12

社内ツールや CI に組み込みやすく、改変版の再配布時にも条件を確認しやすいよう、本体には [MIT](../../LICENSE) を選んだ。コピーや重要な部分を配布する場合は、著作権表示と許諾表示を残す。[MIT の原文](https://opensource.org/license/mit)を参照。

比較した [Apache License 2.0](https://www.apache.org/licenses/LICENSE-2.0) は第3条で特許許諾を明記し、第4条で変更ファイルの表示や該当する NOTICE の扱いを定める。今回は短く単純な配布条件を優先した。明示的な特許許諾が必要になった場合は改めて検討する。

## 依存関係

初回確認時の CLI の NuGet 依存は、直接参照の YamlDotNet、System.CommandLine、JsonSchema.Net、JsonPointer.Net と推移的参照の Json.More.Net、Humanizer.Core。復元した全6件のパッケージメタデータは MIT。テスト専用の依存には Apache-2.0 も含む。版の選定については [ADR 0002](0002-validation.md) を参照。

本体の LICENSE は第三者の著作権表示を代替しない。バイナリや Global Tool を配布する前に、実際に同梱するライブラリとランタイムの版、ライセンス、著作権表示、必要な告知を確認し、配布物に含める。
