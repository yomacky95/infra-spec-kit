# 開発状況

<a id="release-190"></a>

## 1.9.0 公開後の確認

2026-12-26 · [公開物の検証 #203](https://github.com/yomacky95/infra-spec-kit/issues/203) · [タグ実行](https://github.com/yomacky95/infra-spec-kit/actions/runs/51903852097) · [変更履歴](../CHANGELOG.md#190)

- `v1.9.0`（`e4e0de6`）の全593テスト、6環境での配布検査、プレビュー、両配布先への公開が成功。タグ実行の成果物 `17895445333` と [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.9.0) のノートと添付9件を照合した。[NuGet.org](https://www.nuget.org/packages/infraspeckit/1.9.0) の所有者・署名を確認し、署名を除く59項目の内容が一致した。タグのソース ZIP でもサンプルとプロバイダー定義28ファイルを照合した。
- Windows x64 で公開版を隔離して動作確認した。`dnx` で初回の2件合格を確認し、Tool と単体版で設計の検証、事前検査、2件合格、容量だけを変えた1件不一致と帳票出力を確認した。Codex、Claude Code、GitHub Copilot 用の Skill も両形式から導入できた。公開後に追加したリポジトリの設計変更レビュー例は配布物に含まれない。
- [設計変更レビュー](review.md#design-review)では、Excel と HTML で再試行回数の追加1件、表示名の編集候補は変更分1件・全体3件となった。編集済みカタログを使うテスト仕様書では変更1件・候補0件。複数管理対象の例は追加4件、削除3件、変更1件で、旧版のみの設定を区別できた。
- 文書更新後の Release ビルドは警告・エラーなし。全593テスト、書式、依存台帳47件、リリース手順の検査に合格。推移的な依存を含む NuGet 監査で指摘なし。
- 公開版の再実行は Windows x64 のみ。他 OS は[タグ実行の検査](distribution.md#対応環境と制限)を参照。Azure 実測と実紙での確認は行っていない。

## 1.9.0 リリース準備

2026-12-26 · [準備と公開前検査 #201](https://github.com/yomacky95/infra-spec-kit/issues/201)

- [対象7件](roadmap.md#190-の計画)はすべて完了し、次版への繰り越しはない。1.8.0 では別の差分レポートと照らし合わせていた変更を、設計書・テスト仕様書からたどれるようになった。構成テストの実行結果は引き続き別に確認する。
- [同梱 README](../packaging/README.md) と[変更履歴](../CHANGELOG.md)に移行手順を追加した。Windows x64 のローカル候補で、Tool と単体版の両方から同梱例の手順8を実行した。再試行回数に表示名を付けると、Excel と HTML で設計差分は1件のまま編集候補が1件から0件になる。Markdown と証跡 JSON は設定の追加1件で一致した。
- Release ビルドは警告・エラーなし。593件のテスト、書式、依存台帳47件、リリース手順の検査に合格した。推移的な依存を含む NuGet 監査で指摘なし。
- マージ後に[公開前検査](tag-release.md)を完了し、タグ作成と両配布先への公開の承認を受けた。両公開物を確認して導入例を 1.9.0 に更新した。

<a id="design-review-190"></a>

## 設計変更レビュー（1.9.0 開発時の検証）

2026-12-26 · [作業7件](roadmap.md#190-の計画) · [演習](review.md#design-review) · [判断の根拠](adr/0023-design-review.md)

- #192・#193 で `render --baseline` を追加した。既存の設計比較を使い、帳票用の旧位置を証跡と分けて保持する。移動後の容量変更は1件。同じ添字の別要素は追加と削除で2件とし、削除から新版にはリンクしない。
- #194〜#196 で Excel と HTML の設計書・テスト仕様書に変更一覧と表示名の編集候補を追加した。再試行回数の例では設計差分1件、編集候補は新版全体3件・変更分1件。編集済みカタログでは差分1件・候補0件となる。
- #197 の `diff --markdown` は設定、リソース、管理対象、配列の照合規則ごとに件数だけを要約する。複数管理対象の例は追加4件、削除3件、変更1件。構成テストの実行や外部投稿はしない。
- #198 は Windows x64、SDK 10.0.401 で確認した。Release ビルドは警告・エラーなし。全593テスト、書式、依存台帳47件、リリース手順の検査に合格。推移的依存を含む NuGet 監査で指摘なし。公開版 1.8.0 と開発版を Tool と単体版で各12ケース照合し、既定の終了コード、標準出力、HTML・JSON の内容、Excel のシート名とセル内容が一致した。
- [配布検査](../scripts/Test-DesignReviewDistribution.ps1)で、設計差分、削除、キー付き配列、カタログと Markdown を検証する。開発版のローカル配布候補で Windows x64 単体版とインストールした Tool の出力を照合した。`dnx` でも設計変更の検査に合格した。
- Chrome で幅320・360・1360px の設計書と仕様書を確認し、長い日本語を含む例でも横のはみ出しがなく、Enter と Tab で変更一覧と設定行を往復できた。A4 PDF を生成し、Excel でも3例を白黒 PDF に出力した。22件の長文例の2ページ目で見出しと対象を確認した。実紙、他のブラウザー、実環境の Azure は未確認。公開後の確認は[1.9.0 の記録](#release-190)を参照。

<a id="inventory-180"></a>

## 1.8.0 公開後の実装棚卸し

2026-12-26 · [計画 #191](https://github.com/yomacky95/infra-spec-kit/issues/191) · [調査対象 bb55255](https://github.com/yomacky95/infra-spec-kit/commit/bb552559e2069a30aac68681f7a1a9c8135b9ad2) · [1.9.0 の計画](roadmap.md#190-の計画)

[公開タグ v1.8.0](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.8.0) との差分は利用者向け Skill を含む文書12件。CLI、Core、Excel、スキーマに変更はない。Release ビルドは警告・エラーなし。全573件のテスト、書式、依存台帳47件、リリース手順の検査に合格。推移的な依存を含む NuGet 監査で指摘なし。

| 範囲 | 現在できること | 残る作業 |
| --- | --- | --- |
| 設計と表示カタログ | `init`、`validate`、`catalog scaffold / coverage / plan` で設計と表示名を点検する | [編集案](../src/InfraSpecKit.Core/CatalogCoverage.cs)は新版全体を型・版・パスで集計する。設計変更に関係する分は利用者が選ぶ |
| 設計書とテスト仕様書 | [Excel](../src/InfraSpecKit.Excel/ParameterSheet.cs) と [HTML](../src/InfraSpecKit.Cli/Html/HtmlRenderer.cs) は[保護済みの設計](../src/InfraSpecKit.Core/DesignReader.cs)を描画する。Excel の変更履歴は YAML に記載した内容 | `render` は設計1件を受け取り、計算した差分から該当行へ移動する仕組みはない |
| 設計比較 | [ReviewPlan](../src/InfraSpecKit.Core/ReviewPlan.cs) が論理 ID で照合し、[DesignComparison](../src/InfraSpecKit.Core/DesignComparison.cs) が型と配列規則を考慮して比較する | 内部では旧・新の位置をたどるが、証跡の差分1件に記録するパスは1つ。削除には旧版、それ以外には原則新版の位置を使う |
| 構成テストと証跡 | `preflight`、保存 JSON または明示した Azure 対象の `test`、`test --baseline` による設計差分と新版の判定の併記 | 変更箇所と検査結果を突き合わせる必要がある。複数環境の事前検査や再実行は個別に行う |
| 結果レビュー | `compare-results` と `compare-history` で隣接した実行を比較し、HTML と Markdown を生成する | 履歴は保存 JSON 由来の証跡が対象。実行結果がない段階の設計レビューには `diff` を使う。設計差分の Markdown は未対応 |

### 公開版で確認した設計変更の例

Windows x64、SDK 10.0.401 で [1.8.0 の両配布形式](#release-180)を使用した。以下は [samples](../samples) のファイル名。生成した HTML と証跡 JSON は両形式で一致した。

| 比較した設計・操作 | 実測と次版の確認点 |
| --- | --- |
| `widgets.yaml` → `widgets-retry.yaml` | `diff` は再試行回数の追加1件。旧設計で作ったひな形に新版の `catalog plan` を実行すると ADD 1・UPDATE 2 で終了1。再試行回数の表示名だけを追加すると UPDATE 2 が残り、`reviewed-catalogs` では候補0件で終了0。両カタログで Excel・HTML 設計書・テスト仕様書を生成できた |
| `change-history.yaml` → `targets.yaml` | リソース追加2件、用途・理由・要件の変更と追加3件、設定削除3件で合計8件。`/sku` 削除は1件。[保存データ](../samples/offline/targets-drift.json)で `test --baseline` は終了1、`diff` は終了0。[両証跡の設計部分](../scripts/Test-DesignDiffDistribution.ps1)は一致した |
| `keyed-arrays-before.yaml` → `keyed-arrays.yaml` | 順序だけを変えた場合は0件。容量も変更すると旧添字0の要素に対応する新版の `/properties/routes/1/capacity` に変更1件 |
| `keyed-arrays.yaml` のコピーで2番目のキーだけを差し替える | 旧版の削除と新版の追加が両方とも `/properties/routes/1` に現れた。パスだけでリンクすると別の要素に移動する |
| `widgets.yaml` のコピーで容量を数値の `0` から文字列の `"0"` に変更 | `typeChanged` が1件。見た目が同じセルの文字列からは判定できない |

`render --baseline` と `diff --markdown` は両形式とも終了2でファイルを作らなかった。今回の確認はオフラインで行った。Azure 実測、他 OS での再実行、印刷の目視確認は行っていない。

<a id="release-180"></a>

## 1.8.0 の公開と実行履歴の確認

2026-12-26（日本時間） · [公開後の確認 #189](https://github.com/yomacky95/infra-spec-kit/issues/189) · [タグ実行](https://github.com/yomacky95/infra-spec-kit/actions/runs/51815268947) · [229421e](https://github.com/yomacky95/infra-spec-kit/commit/229421e75728a4695caee25325656f919f37f854)

- [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.8.0) の添付9件は公開 SHA-256 とタグ実行の成果物 `17859598059` に一致した。マニフェスト、SHA256SUMS の8件とリリースノートを照合した。ソース ZIP のサンプル26件、プロバイダー定義2件、スキーマ15件もタグと一致した。
- [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.8.0) の所有者とリポジトリ署名を確認した。署名を除く全59ファイルがタグ実行の候補と一致した。フィードへの反映後、隔離環境でグローバル導入と `dnx` の両方で `1.8.0+229421e` から始まる版を確認した。
- タグ実行は SDK 10.0.405、同梱ランタイム 10.0.16。macOS Arm64 の再試行後、[全6環境](distribution.md#対応環境と制限)で Tool と単体版の結果が一致した。公開後の動作確認は Windows x64、SDK 10.0.401。Azure には接続していない。
- 公開した両形式で同梱例の手順1〜7、Excel・HTML の出力、判定の再現、3種類のエージェント向け手順の導入と上書き拒否を確認した。[4回分の演習](tutorial.md#history)では、並べ替え後に解消1件、次の区間で新規不一致1件、最後の除外で比較不能7行・論理 ID 1件となった。キー照合を外すと最初の区間は全6行が比較不能になった。
- 文書更新時の Release ビルドは警告・エラーなし。全573件のテスト、書式、依存台帳47件、リリース手順の検査に合格した。推移的依存を含む NuGet 監査で指摘なし。

## 1.8.0 リリース準備

2026-12-26 · [準備と公開前検査 #187](https://github.com/yomacky95/infra-spec-kit/issues/187)

- [対象6件](roadmap.md#180-の計画)はすべて完了し、次版への繰り越しはない。1.7.0 では配列の6行がすべて比較不能だった例で、キー照合を選ぶと移動した要素の解消を確認できる。規則のない2行は比較不能のまま。履歴は保存 JSON 由来の証跡を対象とする。
- 配布候補を 1.8.0 に更新し、[同梱 README](../packaging/README.md) と[変更履歴](../CHANGELOG.md)に移行手順を記載した。Windows x64 でローカルの Tool と単体版の両方を使い、同梱例の手順1〜7、4回分の配列の履歴と各区間の比較、HTML と Markdown の件数、再現失敗時の中止、3種類のエージェント用手順の導入を確認した。
- Release ビルド（警告・エラーなし）、573件のテスト、書式、依存台帳47件、リリース手順の検査に合格した。推移的な依存を含む NuGet 監査で指摘なし。
- [公開前検査](tag-release.md)を経てタグ作成と公開の承認を受けた。両配布先の実物を確認後に導入例を 1.8.0 に更新した。

## 実行履歴と比較レビュー（1.8.0）

2026-12-26 · [作業6件](roadmap.md#180-の計画) · [演習](tutorial.md#history) · [判断表](review.md#比較不能の読み方) · [ADR 0022](adr/0022-history.md)

- #177・#178 は比較不能の明細を残したまま、識別できる論理 ID 数、実行全体、識別不能を表示。概要から各グループの先頭へ移動できる。
- #182 は全回の判定を再現してから同じキー規則をたどる。#183 は一覧順で隣り合う実行に2回比較を適用する。#184 はその結果からローカルに件数だけの Markdown を作る。
- #179 は Windows x64、SDK 10.0.401 で Release ビルド、573件のテスト、書式と依存台帳を検査した。ローカル Tool と win-x64 単体版で4回の履歴を検証し、各区間の JSON と単独比較が一致した。最初は移動した経路の容量が解消1件、次は別経路の新規不一致1件、最後の除外は比較不能7行・1 ID。同じ経路で再発する例も確認した。途中の ERROR は通常比較で結果を伴う終了2、再現時は出力なしの終了2。
- 公開版 1.7.0 の Tool と単体版で作った証跡で各15ケースを検査した。通常比較12件のテキスト・JSON・終了コードを維持し、再現成功2件と中止1件も確認した。架空型の除外3行・1 ID、設計値変更3行・3 ID、Storage の除外9行・1 ID、実行全体のエラー、保護された重複、配列、比較不能ゼロを含む。
- Windows のヘッドレス Chrome で長い ID 36件の比較 HTML を開いた。幅320・360・1360px で横のはみ出しがなく、最後のリンクから Enter で明細に移動し、Tab と Enter で概要に戻れた。印刷用レイアウトと A4 PDF 生成まで確認。実紙、ほかのブラウザー、読み上げ、実環境の Azure は未確認。タグ作成・公開は別作業。

## 1.8.0 のリリース範囲の見直し

2026-12-25 · [計画 #181](https://github.com/yomacky95/infra-spec-kit/issues/181) · [4機能と作業順](roadmap.md#180-の計画)

[変更履歴](../CHANGELOG.md)を振り返ると、1.3.0 で2回の結果比較、1.4.0 で比較 HTML の表示名、1.5.0 でカタログ編集案の JSON、1.6.0 でレビュー手順、1.7.0 で判定の再現を提供した。比較を使う人は今も、複数の比較結果を開き、確認先を数え、PR に載せる内容を手で抜き出す。[当初の計画](https://github.com/yomacky95/infra-spec-kit/issues/176)で扱った確認先の表示に、配列の照合、履歴、共有用の要約を加えた。いずれも計画段階。

### 配列の並べ替えと途中の再発

Windows x64 で公開版 `1.7.0+37406fc` の Tool と単体版を使い、以下の隣接6区間と、架空型の初回から3回目の直接比較を実行した。各7ケースで前後の設計と保存 JSON を明示し、再現検査を有効にした。終了コード、スキーマに適合する比較 JSON、HTML のハッシュが両形式で一致した。

| 公開サンプル | 入力の作り方 | 1.7.0 での結果 |
| --- | --- | --- |
| [配列の設計](../samples/keyed-arrays.yaml)と[保存 JSON](../samples/offline/keyed-arrays.json) | 初回は容量10の要素の実測値を11にする。2回目は設計の `routes` の順序を反転し、保存データを元に戻す。3回目は容量20の要素の実測値を21にする。4回目は対象を除外する | 最初の2区間はそれぞれ比較不能6行。解消も新規不一致も0件。最後の区間は比較不能7行。各区間で終了1 |
| [架空型の設計](../samples/widgets.yaml)と[保存 JSON](../samples/offline/widgets.json) | 設計は固定し、保存データの容量を 10 → 0 → 10 と変え、4回目は対象を除外する | 解消1件（終了0）→ 新規不一致1件（終了1）→ 比較不能3行（終了1）。初回と3回目だけを比べると継続中の不一致1件（終了1）になり、途中の解消は分からない |

配列の例で、前回と今回の `/properties/routes/0/capacity` は別要素を指す。[既存の比較規則](adr/0020-result-comparison.md)は添字だけで解消と判断しない。新しい照合を選んだ場合に限り、両回の規則とキーから対応を確認し、前後のパスを区別する計画。規則のない `stages` は引き続き比較不能とする。

この検査は公開版の挙動を記録したもの。利用頻度、実環境での効果、新機能の性能と操作性は未確認。

## 1.7.0 公開後の実装棚卸し

2026-12-25 · [計画 #176](https://github.com/yomacky95/infra-spec-kit/issues/176) · [1.8.0 の優先順位](roadmap.md#180-の計画)

[公開タグ v1.7.0](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.7.0) から [main の 2279e9d](https://github.com/yomacky95/infra-spec-kit/commit/2279e9da74e38dd86783acd4d47ea708cb858d5f) までの差分は利用者向け Skill を含む文書11件。CLI、Core、Excel のコードとスキーマは同じ。Release ビルドの警告・エラーは0件。全564テスト、書式、依存台帳47件とリリース手順の検査に合格した。

| 範囲 | 実装済みの機能 | 判断できないこと・制約 |
| --- | --- | --- |
| [設計とカタログ](cli-reference.md) | `init`、`validate`、`catalog scaffold / coverage / plan`。表示名の編集案は JSON でも取得できる | カタログの表示名だけでは API 制約の充足を示さない。編集案の適用は利用者が行う |
| [設計書](../src/InfraSpecKit.Excel/ParameterSheet.cs)・[テスト仕様書](../src/InfraSpecKit.Cli/Html/HtmlRenderer.cs) | 管理対象と変更履歴を含む Excel、HTML 設計書、HTML テスト仕様書を生成する | 設計から作る仕様書に実行結果は含まれない |
| [事前検査](../src/InfraSpecKit.Core/PreflightResult.cs)・[テスト](../src/InfraSpecKit.Core/OfflineTest.cs) | 入力の対応を事前に調べ、保存 JSON または明示した [Azure の読み取り](../src/InfraSpecKit.Cli/Azure/ArmTest.cs)で構成を検査する | `ready` は合格を意味しない。Azure の応答を証跡から復元できない |
| [差分・報告](review.md)・[再現検査](adr/0021-snapshot-replay.md) | 設計差分とテスト証跡を分け、前後の判定を5区分で比較する。保存 JSON があれば両回の判定を照合できる | 同じ判定になる別入力や、前後一式の入れ替えは検出できない。再現できても検査の定義が異なれば比較不能 |
| [配布](distribution.md#対応環境と制限)・[Skill](../src/InfraSpecKit.Cli/SkillInstaller.cs) | .NET Tool と単体版6種。3種類のエージェントに手順とサンプルを導入できる | 単体版の正式対応は Ubuntu 24.04 x64・Arm64。Windows と macOS は参考配布 |

### 同じ比較不能3行でも確認先は異なる

Windows x64、.NET SDK 10.0.401。公開した Tool と単体版（ともに `1.7.0+37406fc`）で各19ケースを実行した。比較結果を生成した各18ケースで終了コード、[スキーマ](../schemas/result-comparison.schema.json)に適合する JSON、HTML のハッシュが両形式で一致した。下表の ID 数は比較不能の明細から別途数えたもので、1.7.0 の[比較 HTML](../src/InfraSpecKit.Cli/Html/ResultComparisonRenderer.cs) が表示する件数は行数。

| 入力の変更（通常比較） | 比較不能の行数 | 表示可能な ID 数 | 内訳 | 終了 |
| --- | ---: | ---: | --- | ---: |
| 架空型を変更せず再実行 | 0 | 0 | 継続合格2件 | 0 |
| 今回だけ除外 | 3 | 1 | SKIP 1行と今回の記録なし2行 | 1 |
| 前回だけ除外 | 3 | 1 | SKIP 1行と前回の記録なし2行。今回は2項目とも合格 | 1 |
| 今回だけ応答が欠落 | 3 | 1 | 対象の ERROR 1行と今回の記録なし2行 | 2 |
| 今回の保存 JSON が `{}` | 3 | 1 | 実行全体の ERROR 1行と前回の ID が残る2行 | 2 |
| 両回とも `{}` | 1 | 0 | 実行全体の ERROR 1行 | 2 |
| 3対象で容量の期待値を変更 | 3 | 3 | `definitionChanged` が各1行 | 1 |
| 3対象のうち1件を除外し、別の1件が欠落 | 6 | 2 | SKIP と ERROR が各1行、今回の記録なし4行 | 2 |
| 同じ ID でリソース名を変更 | 2 | 1 | `targetChanged` が2行。同じ実体とはいえない | 1 |
| Storage を今回だけ除外 | 9 | 1 | SKIP 1行と今回の記録なし8行 | 1 |

再現には [widgets.yaml](../samples/widgets.yaml) と [widgets.json](../samples/offline/widgets.json) を使う。今回の保存データだけを `{"resources":{},"skipped":["widget"]}` にすると除外、`{"resources":{}}` にすると応答欠落になる。両回で `test --snapshot` に `--evidence` を付け、各証跡を [compare-results](review.md#前回と今回のテスト結果を比較する) に渡す。3対象の例は設計と応答をそれぞれ3つに複製し、ID と名前を区別して、今回の設計と応答の容量をすべて 0 から 10 に変更した。

[再現検査](cli-reference.md#保存-json-から判定を再現する)を追加した除外・容量変更・配列の3ケースは通常比較と同じ結果になった。応答欠落では通常比較と同じ終了 2 でも、再現検査は比較前に止まり、標準エラーのみで JSON と HTML が出なかった。

### 配列と保護項目の境界

- [キー付き配列の設計](../samples/keyed-arrays.yaml)と[保存 JSON](../samples/offline/keyed-arrays.json)で単回の検査は合格。同じ証跡を両側に指定すると、比較不能6行、論理 ID は1件。理由はすべて `array`。[単回のキー照合](adr/0015-array-matching.md)で並べ替えに対応しても、[証跡間の比較](adr/0020-result-comparison.md)では添字だけで同一の要素とみなさない。
- [保護された子項目](../tests/InfraSpecKit.Tests/ResultComparisonTests.cs)を2つ用意した例は `ambiguous` 4行・1 ID。子の名前は出力されなかった。一方、論理 ID 自体が `[MASKED]` の例は `protected` 2行・識別可能な ID は0件。実行全体を示す null とも区別が必要。
- 大文字小文字だけが違う `alpha` と `Alpha` を含む3対象は、[証跡の読込](../src/InfraSpecKit.Core/RecordedRun.cs)と同じ序数比較で3 ID。別の例で同じ ID に解消と設計変更が混在した場合も、集計対象は[比較不能に分類された行](../src/InfraSpecKit.Core/ResultComparison.cs)に限る。

今回は匿名のサンプルによるオフライン検証。実環境での発生頻度、Azure 接続、他 OS での追加ケースと、計画中の表示の使い勝手は未確認。

## 1.7.0 の公開と判定の再現検査

2026-12-25（日本時間） · [公開後の確認 #174](https://github.com/yomacky95/infra-spec-kit/issues/174) · [タグ実行](https://github.com/yomacky95/infra-spec-kit/actions/runs/51792054377) · [37406fc](https://github.com/yomacky95/infra-spec-kit/commit/37406fc85a0aaee12f16997b772e00b139a0de63)

- [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.7.0) の添付9件は公開ダイジェストとタグ実行の成果物 `17851655273` に一致。SHA256SUMS の8件、マニフェスト、リリースノートを照合した。ソース ZIP のサンプル26件、プロバイダー定義2件、スキーマ12件もタグと一致した。
- [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.7.0) の所有者とリポジトリ署名を確認した。署名を除く全59ファイルがタグ実行の候補と一致した。インデックスへの反映後、隔離環境でグローバル導入と `dnx` の両方で `1.7.0+37406fc` から始まる版を確認した。
- タグ実行の[全6環境](distribution.md#対応環境と制限)で Tool と単体版の結果が一致した。公開後の実行確認は Windows x64、.NET SDK 10.0.401。Azure には接続していない。
- 公開した両形式で同梱例の手順1〜6を確認した。初回は2件合格。容量を変えると合格1件・不一致1件（終了 1）、元に戻すと解消1件・継続合格1件。Excel・HTML の生成と3種類のエージェント向け手順の導入・上書き拒否も確認した。
- 公開サンプルを使った[演習](tutorial.md#replay)の13コマンドを両形式で実行した。再現検査では保存データの修正で解消1件（終了 0）、期待値の変更で `definitionChanged` による比較不能1件（終了 1）。旧設計を取り違えると標準エラーに理由が出て、比較 JSON を出さずに終了 2 となった。
- 1.6.0 の証跡でも Storage と架空型の[各11ケース](#170-向けの判定の再現検査)を両形式で再確認した。通常比較の出力は 1.6.0 と一致。再現検査で同じ判定になる別入力は検出できないため、取得元と実行順の記録は引き続き必要。

## 1.7.0 リリース準備

2026-12-25 · [準備と公開前検査 #172](https://github.com/yomacky95/infra-spec-kit/issues/172)

- 配布候補を 1.7.0 に更新し、[同梱 README](../packaging/README.md) と[変更履歴](../CHANGELOG.md)に 1.6.0 からの移行方法を記載した。注文受付の例では、前回の不一致を再現できる場合と保存 JSON を取り違えた場合を試せる。
- Windows x64 で Release ビルド（警告・エラーなし）、全564テスト、書式、依存台帳47件とリリース手順の検査に合格。推移的な依存を含む NuGet 監査で指摘なし。ローカルの Tool で同梱例の手順1〜6と3種類のエージェントへの導入を確認した。
- マージ後のコミットで行う[公開前検査](tag-release.md)の結果と未確認範囲は #172 に記録する。タグ作成と公開は別途承認を受ける。両配布先の実物を確認するまでは公開版の導入例を 1.6.0 に保つ。

## 1.7.0 向けの判定の再現検査

2026-12-25 · [照合規則 #167](https://github.com/yomacky95/infra-spec-kit/issues/167) · [CLI #168](https://github.com/yomacky95/infra-spec-kit/issues/168) · [両形式の検証 #169](https://github.com/yomacky95/infra-spec-kit/issues/169)

- 開発版の [比較前の任意検査](cli-reference.md#保存-json-から判定を再現する)を追加した。両回の設計と保存 JSON で [判定を再現](adr/0021-snapshot-replay.md)し、検査ごとの状態・理由・出現回数を照合する。[追加演習](tutorial.md#replay)では A が解消、B が設計変更で比較不能、B の旧設計を取り違えた場合は比較前に中止となる。公開版の導入例は 1.6.0 を維持した。
- Windows x64、.NET SDK 10.0.401。公開版 `1.6.0+b16071f` とローカルの開発版 `1.6.0+a5569c3` を別々に導入した。版番号の切り替えはリリース準備時に行う。Tool と単体版のそれぞれで、公開版が出力した Storage と架空型の証跡を読み、各11ケースを通常比較と再現検査で実行した。
- 通常比較は全ケースで公開版の終了コード、JSON、HTML と一致した。再現検査では保存データの修正、期待値の変更、除外、同数で別の不一致、別入力で同じ判定の5ケースで同じ結果を確認した。応答欠落、旧設計の省略・取り違え、前回または今回の保存データの取り違え、片側だけの指定の6ケースは終了 2 で標準エラーだけを出し、比較結果を生成しなかった。
- Release ビルドは警告・エラーなし。全564テスト、書式、依存台帳47件、リリース手順の検査に合格した。単体版6種を生成し、手元では Windows x64 単体版と分離したグローバルツール、`dnx` で配布検査を実施した。Azure には接続していない。入力の原本や実行順は証明できないため、[実行時の記録](review.md#pr-review)の確認が引き続き必要。

## 1.6.0 公開後の実装棚卸し

2026-12-25 · [計画 #166](https://github.com/yomacky95/infra-spec-kit/issues/166) · [1.7.0 の優先順位](roadmap.md#170-の計画)

公開タグ [v1.6.0](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.6.0) と [main の 87701b9](https://github.com/yomacky95/infra-spec-kit/commit/87701b9ed18ba66c10eec37d485eabc795b91132) の差分は、導入例や同梱手順の原文を含む文書9件。CLI、Core、Excel のコードとスキーマに変更はない。Windows x64、.NET SDK 10.0.401 で Release ビルドの警告・エラーは0件。全552テスト、書式、依存台帳47件、リリース手順の検査に合格した。

| 範囲 | 現在できること | 判断の境界 |
| --- | --- | --- |
| [設計・カタログ](../src/InfraSpecKit.Cli/Program.cs) | YAML 起点の検証、表示定義のひな形・不足・編集案の出力 | 表示名と API 制約は独立する。編集案の適用は利用者が行う |
| [Excel](../src/InfraSpecKit.Excel/ParameterSheet.cs)・[HTML](../src/InfraSpecKit.Cli/Html/HtmlRenderer.cs) | 管理対象別の設計値、変更履歴、設計書やテスト仕様書を出力 | 設計書や仕様書だけでは実行結果は分からない |
| [事前検査](../src/InfraSpecKit.Core/PreflightResult.cs)・[構成テスト](../src/InfraSpecKit.Core/OfflineTest.cs) | 入力の対応を調べ、保存 JSON または明示した [ARM GET](../src/InfraSpecKit.Cli/Azure/ArmTest.cs) で検査 | 事前検査では値を比較しない。Azure の応答は証跡から復元できない |
| [設計差分](../src/InfraSpecKit.Core/ReviewPlan.cs)・[証跡の読込](../src/InfraSpecKit.Core/RecordedRun.cs) | 設計変更とテスト判定を分け、証跡の形式、集計、論理 ID、要件、検査パスなどを確認 | 同じ ID・パスのまま変更した期待値や、当時の入力ファイルは証跡だけでは確定できない |
| [結果比較](../src/InfraSpecKit.Core/ResultComparison.cs)・[比較 HTML](../src/InfraSpecKit.Cli/Html/ResultComparisonRenderer.cs) | 前後の判定を5区分に集計し、比較不能の理由や設定項目名を表示 | [CLI](../src/InfraSpecKit.Cli/CompareResultsCommand.cs) は旧設計を省くと両回に今回の設計を使う。証跡の時系列も指定順に従う |

### 前後の設計と証跡の取り違え

公開版の Tool と Windows x64 単体版（いずれも `1.6.0+b16071f`）で、[架空型の容量](../samples/widgets.yaml)を 0 → 10、[Storage のリージョン](../samples/storage.yaml)を japaneast → japanwest とする例を別々に試した。前回は変更前の設計と変更後の値を持つ保存 JSON を使い、それぞれ1件だけ不一致にした。他の項目は固定した。

| 今回の合格を得た方法 | 比較時に指定した設計・順序 | 変化した検査の扱い | 比較の終了コード |
| --- | --- | --- | ---: |
| 保存データを戻した | 前後とも旧設計を明示 | 解消1件 | 0 |
| 保存データを戻した | 共通の旧設計だけを指定 | 解消1件 | 0 |
| 期待値を変えた | 旧設計と新設計を明示 | 比較不能1件（`definitionChanged`） | 1 |
| 期待値を変えた | 新設計だけを指定 | 解消1件。旧設計を渡した場合と判定が変わる | 0 |
| 期待値を変えた | 前回に別の期待値を持つ設計を指定 | 比較不能1件。誤った旧設計も受理された | 1 |
| 保存データを戻した | 共通の旧設計で証跡を逆順に指定 | 新規の不一致1件 | 1 |

2種類 × 6通りで両形式の終了コードと比較 JSON が一致し、[スキーマ](../schemas/result-comparison.schema.json)に適合した。[既存の回帰テスト](../tests/InfraSpecKit.Tests/ResultComparisonTests.cs)は正しい設計を明示した解消と設計変更を確認する。旧設計の省略は共通の設計を使うための既存仕様で、一律に禁止すると2行目の利用者にも影響する。

**保存 JSON があると、どこまで検出できるか。** 各回の `test --evidence` を実行し直し、`result.summary` と `result.checks` を別々に照合した。以下は手元の検証結果で、1.6.0 の比較コマンドは再実行しない。

- 新設計と前回の保存 JSON では合格するため、記録された FAIL を再現できない。別の項目（`featureEnabled` または `allowBlobPublicAccess`）だけが失敗する例では集計が同じでもパスが異なる。集計だけでなく、個々の判定を照合する必要がある。
- 前回の期待値をさらに別の値（20 または eastus）にしても、同じパスで同じ理由の FAIL になった。実測側だけを別の不一致値にした場合も全判定が一致した。再現できたことだけで原本や実行順は証明できない。[前後の記録](review.md#pr-review)を引き続き確認する。

### 比較不能の件数と確認対象

2項目合格の架空型1件について、今回だけ除外した場合と保存 JSON から応答を外した場合を両形式で試した。どちらも比較不能は3行。リソース単位の `notEvaluated` 1行と、前回にしかない検査の `noCurrentCheck` 2行だった。除外は SKIP（比較の終了 1）、欠落は ERROR（同 2）。[比較 HTML](../src/InfraSpecKit.Cli/Html/ResultComparisonRenderer.cs) の件数は行数で、調査対象はいずれも1リソースだった。

今回は匿名サンプルによるオフライン検証。Azure の実測、他 OS での再現、実際の利用での発生頻度は未確認。

## 1.6.0 の公開とレビュー手順の検証

2026-12-25（日本時間） · [公開後の確認 #164](https://github.com/yomacky95/infra-spec-kit/issues/164) · [タグ実行](https://github.com/yomacky95/infra-spec-kit/actions/runs/51620879154) · [b16071f](https://github.com/yomacky95/infra-spec-kit/commit/b16071f7ae45edd51cc80aaa392e62c88b8324d0)

- [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.6.0) の添付9件を取得し、公開ダイジェストとタグ実行の成果物 `17782956910` に照合した。SHA256SUMS の8件、マニフェスト、リリースノートが一致した。ソース ZIP のサンプル26件、プロバイダー定義2件とスキーマ12件もタグと一致した。
- [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.6.0) の所有者とリポジトリ署名を確認した。署名を除く全59ファイルがタグ実行のパッケージと一致した。通常のインストールには反映まで時間差があった。反映後に分離環境でグローバル導入と `dnx` を試し、両方で `1.6.0+b16071f` から始まる版を確認した。
- タグ実行で [6環境](distribution.md#対応環境と制限)の Tool と単体版の結果が一致した。macOS Arm64 は実行環境不足で4回とも開始前にキャンセルされ、5回目に合格した。公開後の動作確認は Windows x64、.NET SDK 10.0.401。Azure には接続していない。
- 公開した両形式で初回は2件合格。保存データの容量を変えると合格1件・不一致1件（終了 1）、元に戻すと解消1件・継続合格1件になった。Excel と HTML の出力、3種類の導入先で手順の版表記と上書き拒否を確認した。
- 公開ソースのサンプルを使い、[9通り](#公開版で確認した9通り)の終了コード、証跡、比較 JSON と理由を両形式で照合した。[期待値だけを変更した例](tutorial.md#テストが合格に変わった理由を調べる)では、今回のテストは合格でも比較は `definitionChanged` で比較不能（終了 1）。設計差分の証跡をテスト証跡として渡すと終了 2 となり、比較 JSON は出力されなかった。

## 1.6.0 リリース準備

2026-12-24 · [準備と公開前検査 #162](https://github.com/yomacky95/infra-spec-kit/issues/162)

- 本体の版と同梱 README を 1.6.0 に合わせた。変更履歴に PR レビューの判断表、設計変更と解消を区別する演習、エージェント向け手順の更新方法を記載した。両配布先の実物を確認するまで公開版の導入例は 1.5.0 を維持する。
- Windows x64、.NET SDK 10.0.401。Release ビルドは警告・エラーなし。全552件のテスト、書式、依存台帳47件、リリース手順の検査に合格した。推移的な依存関係を含む NuGet 監査で指摘なし。
- 一時導入した Tool で同梱例の手順1〜5を確認した。編集案は修正2件から0件になり、テスト結果の比較は解消1件・継続合格1件。3種類の導入先の版表記と上書き拒否、判断表への案内も確認した。マージ後の対象コミット、予行演習、互換性、公開前検査の結果と未確認範囲は #162 に記録した。

## 1.6.0 向けの PR レビュー手順

2026-12-24 · [演習 #157](https://github.com/yomacky95/infra-spec-kit/issues/157) · [判断表 #158](https://github.com/yomacky95/infra-spec-kit/issues/158) · [両形式の検証 #159](https://github.com/yomacky95/infra-spec-kit/issues/159)

- [同じ前回から2通りを比べる演習](tutorial.md#テストが合格に変わった理由を調べる)と[PR の判断表・記入例](review.md#pr-review)を追加した。保存データを直した場合は解消1件、期待値だけを変えた場合は比較不能1件。後者は旧設計が特定できないと解消と取り違えるため、設計と証跡を対で管理する。
- Windows x64、.NET SDK 10.0.401。公開版の NuGet Tool と単体版（`1.5.0+64c8caa`）を別々の空の作業先で実行し、[下表の9通り](#公開版で確認した9通り)を再検証した。今回は両回の事前検査も実施。前回だけ応答が欠落した例では前回の事前検査が終了 1、今回は 0。販売管理の例では両回とも除外があり終了 1、その他の前回事前検査は終了 0。設計差分、事前検査、テスト、比較の終了コードと各 JSON が両形式で一致し、比較 JSON は全例で専用スキーマに適合した。
- 既存の[比較テスト](../tests/InfraSpecKit.Tests/ResultComparisonTests.cs)は同数の不一致や定義変更などを個別に確認している。演習のコマンドと判定を一続きで確認するテスト、前回の ERROR と誤った種類の証跡で同じ終了 2 でも比較結果の有無が異なることを確認するテストを追加した。設計差分の証跡を渡す負例では公開版の両形式でも標準出力は空だった。
- Release ビルドは警告・エラーなし、テスト552件、書式、依存台帳47件、リリース手順の検査に合格。更新した手順はローカルビルドで3種類の導入先に展開し、判断表へのリンクと旧版の制約を確認した。公開済みの 1.5.0 に同梱される手順は変わらない。検証は匿名の保存 JSON に限り、Azure 接続、他 OS、実際の利用者の PR は対象外。

## 1.5.0 公開後の実装棚卸し

2026-12-24 · [計画 #156](https://github.com/yomacky95/infra-spec-kit/issues/156) · [1.6.0 のロードマップ](roadmap.md#160-の計画)

[タグ v1.5.0 と main の比較](https://github.com/yomacky95/infra-spec-kit/compare/v1.5.0...a9387503d04767a57088f60d2a257e05fe924c2b)は、文書と同梱する手順10ファイル、チュートリアルを検査するテスト1ファイル。実行時の C#、依存関係、スキーマは同じ。導入手順はビルド時に埋め込むため、公開済みの配布物と main の本文は区別する。

| 既存の実装 | PR で読み取れること | 判断の限界 |
| --- | --- | --- |
| [設計差分](../src/InfraSpecKit.Core/DesignComparison.cs) | 旧設計と新設計の差分。設計だけの証跡では `result` が null | 差分があっても生成成功は終了 0。実際のリソースの変更は示さない |
| [事前検査](../src/InfraSpecKit.Core/PreflightResult.cs) | 保存 JSON との対応、意図した除外と入力不備 | `ready` でも値の検査は未実施 |
| [単回のテスト](../schemas/test-result.schema.json) | 各回の PASS・FAIL・ERROR・SKIP と理由 | 不一致の合計が同じでも内訳は変わる |
| [前後の比較](../src/InfraSpecKit.Core/ResultComparison.cs) | 比較できる判定の変化と比較不能の理由 | [終了コード](../src/InfraSpecKit.Cli/CompareResultsCommand.cs)だけでは新規の失敗を数えられない。比較不能の件数は行数 |
| [既存のレビュー例](review.md)と[テスト](../tests/InfraSpecKit.Tests/ResultComparisonTests.cs) | 同数の不一致、期待値変更、除外や入力エラーの扱い。比較 HTML には項目名も付けられる | 各実行で使った設計を保管し、PR に何を記録するかを決める手順が個別の例に分かれている |

### 公開版で確認した9通り

Windows x64 で NuGet の Tool と GitHub Releases の単体版（ともに `1.5.0+64c8caa`）を実行した。各行で `diff`、今回の `preflight --snapshot`、前後の `test --evidence`、両設計を指定した `compare-results --format json` を実行。両形式で終了コードと比較 JSON が一致し、[専用スキーマ](../schemas/result-comparison.schema.json)に適合した。表の数字は終了コード。入力不備でもテストを実行したのは異常系の観察用で、実運用では先に入力を直す。

| 条件 | 事前検査 | テスト 前→後 | 比較 | 比較の内訳 |
| --- | ---: | --- | ---: | --- |
| 両方合格 | 0 | 0→0 | 0 | 継続合格2 |
| 保存データの容量を変更 | 0 | 0→1 | 1 | 新規1、継続合格1 |
| 同じ不一致が続く | 0 | 1→1 | 1 | 継続不一致1、継続合格1 |
| 保存データを戻す | 0 | 1→0 | 0 | 解消1、継続合格1 |
| 期待値だけ変更 | 0 | 1→0 | 1 | 比較不能1、継続合格1 |
| 今回は対象を除外 | 1 | 0→1 | 1 | 比較不能3。今回 SKIP が1件 |
| 今回の応答が欠落 | 1 | 0→2 | 2 | 比較不能3。今回 ERROR が1件 |
| 前回の応答が欠落 | 0 | 2→0 | 2 | 比較不能3。前回 ERROR が1件 |
| [販売管理の2回分](review.md#前回と今回のテスト結果を比較する) | 1 | 1→1 | 1 | 新規1、継続不一致1、解消1、継続合格5、比較不能1 |

- 最初の8行は[架空型](../samples/widgets.yaml)と[保存データ](../samples/offline/widgets.json)のコピーを使った。容量は 0 と 10 を切り替えた。`diff` は全行で終了 0、期待値を変えた行だけ設計差分1件だった。
- **期待値を変えた場合の注意。** 保存データの容量を 10 に固定し、期待値を 0 から 10 に変えた。旧設計を `--previous-design` に渡すと `definitionChanged`。同じ証跡で旧設計を省き、新設計を両方に使うと解消1件、終了 0 になった。[証跡に期待値を残さない設計](adr/0020-result-comparison.md)のため、どの設計を使ったかは証跡だけでは確認できない。
- 除外は `incomplete / excluded`、応答欠落は `invalid / missingResource`。前回の個別検査2行に今回の対応がなく、リソース全体の未評価1行が加わる。比較不能3行は3リソースの失敗を意味しない。
- 追加の負例で、前回のテスト証跡の代わりに設計差分の証跡を指定すると両形式で終了 2、標準出力は空だった。ERROR を含む正しい証跡では終了 2 でも比較 JSON が得られた。

今回の範囲は匿名の保存 JSON に限る。応答欠落はローカルで再現し、Azure の取得失敗や実際の利用者の PR、他の OS では試していない。既存の出力で判断できる範囲を使い、1.6.0 で設計と証跡の対応確認、判断表、両形式の演習を整備する。

## 1.5.0 の公開と編集案の検証

2026-12-24（日本時間） · [公開後の確認 #154](https://github.com/yomacky95/infra-spec-kit/issues/154) · [タグ実行](https://github.com/yomacky95/infra-spec-kit/actions/runs/51582491325) · [64c8caa](https://github.com/yomacky95/infra-spec-kit/commit/64c8caa9485d5a7a82b0cf4d18be7f4861e6adcd)

- [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.5.0) の添付9件を取得し、公開ダイジェスト、タグ実行の成果物 `17766778995`、SHA256SUMS 全8件、マニフェスト、リリースノートを照合した。ソース ZIP のサンプル26件、プロバイダー定義2件とスキーマ12件もタグと一致した。
- [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.5.0) の所有者とリポジトリ署名を確認し、署名を除く全59ファイルがタグ実行のパッケージと一致した。公開ページ、取得先、通常導入の反映に時間差があった。反映後に分離した環境でグローバルインストールと `dnx` を試し、どちらも `1.5.0+64c8caa` から始まる版を確認した。
- タグ実行で Windows、Ubuntu、macOS の各 x64・Arm64 で Tool と単体版の結果が一致した。macOS Arm64 は実行環境不足による開始前のキャンセル後に再試行した。公開後の動作検証は Windows x64、.NET SDK 10.0.401。Azure には接続していない。
- 初回例は2件合格。公開した Tool と単体版で容量を変えると合格1件・不一致1件、終了 1。Excel と HTML の生成、3種類の導入先で版表記と上書き拒否を確認した。
- [編集案の演習](tutorial.md#json-で編集案を読み分ける)で、架空型の同じパスが `add`、`update`、`review` の順に変わり、いずれも終了 1。機密指定を残して日本語名を追記すると `complete`、編集案0件、終了 0。4段階で両形式の JSON が一致し、専用スキーマに適合した。

## 1.5.0 リリース準備

2026-12-24 · [準備と公開前検査 #152](https://github.com/yomacky95/infra-spec-kit/issues/152)

- 本体と同梱 README を 1.5.0 に合わせ、編集案の JSON、導入手順の修正、1.4.0 からの移行方法を変更履歴に記載した。公開版の案内は両配布先の実物確認まで 1.4.0 を維持する。
- Windows x64 で Release ビルド（警告・エラーなし）、全550件のテスト、書式、依存台帳47件とリリース手順の検査に合格。推移的な依存関係を含めた NuGet 監査で指摘なし。
- ローカル Tool で3種類の導入先の版表記と上書き拒否を検証した。同梱例の手順1〜5で、ひな形の編集案は `update` 2件、編集後は0件。比較では解消1件と継続合格1件を確認した。マージ後の配布対象、予行演習、互換性、公開前検査の結果と未確認範囲は #152 に記録する。

## 1.5.0 向けの導入手順とカタログ編集案

2026-12-24 · [版番号の修正 #147](https://github.com/yomacky95/infra-spec-kit/issues/147) · [編集案の JSON #148](https://github.com/yomacky95/infra-spec-kit/issues/148) · [配布検証と演習 #149](https://github.com/yomacky95/infra-spec-kit/issues/149)

- 旧処理で 1.3.0 の対応履歴が 1.4.0 に変わる失敗を再現した。導入例だけを更新するように修正し、元の版と実行版が異なる場合、同じ場合、導入例がない場合を確認した。
- [編集案の JSON](cli-reference.md#編集案の-json) は既存の分類を使い、設定値や表示名を含めない。[演習](tutorial.md#json-で編集案を読み分ける)では同じパスを追加・修正・要確認の順に確認し、機密指定を残したまま担当者が承認した表示名を補うと完了する。
- Windows x64、.NET SDK 10.0.401。Release ビルドは警告・エラーなし、全550件のテスト、書式、依存台帳47件、リリース手順の検査に合格した。開発版 `f43cc25` から Tool と単体版6種を生成。Windows x64 単体版と一時導入した Tool で、3種類の導入先、上書き拒否、編集案4例の JSON 一致、終了 0・1・2 と保護対象の非表示を確認した。
- 公開版 1.4.0 の Windows x64 単体版と開発ビルドで、Storage、架空型の編集前後、複数対象、存在しない版を比較。既定の plan テキストと coverage JSON の出力・終了コードが計10件で一致した。ローカル実行は Windows x64 の匿名サンプルだけで、Azure への接続はない。公開版、パッケージの版番号、依存関係は変更していない。

## 1.4.0 公開後の実装棚卸し

2026-12-24 · [計画 #146](https://github.com/yomacky95/infra-spec-kit/issues/146) · [1.5.0 以降のロードマップ](roadmap.md#150-以降の計画)

[公開タグ v1.4.0 と main の比較](https://github.com/yomacky95/infra-spec-kit/compare/v1.4.0...3df2a1564e7fd0a6a3d1d3b25ba1d42bac52f49b)は文書とエージェント向け手順の10ファイル。C#、スキーマ、依存関係は同じ。手順は [CLI に埋め込む](../src/InfraSpecKit.Cli/InfraSpecKit.Cli.csproj)ため、公開後に本文を訂正しても配布済みの内容は変わらない。

| 作業 | 実装済みの範囲 | 制限と次の判断 |
| --- | --- | --- |
| 設計と検証 | [仕様検証](../src/InfraSpecKit.Core/SpecificationValidator.cs)は単一対象の 1.0 と[複数対象の 1.1](../tests/InfraSpecKit.Tests/ManagementTargetTests.cs) に対応。架空型でも基本検証ができる | API 制約・表示・組織ルールは別々に適用する。新しい型を記述できても実測先は増えない |
| 表示カタログ | [ひな形生成](adr/0017-catalog-scaffold.md)、[不足集計と編集案](../src/InfraSpecKit.Core/CatalogCoverage.cs)がある。複数対象で同じパスに保護対象があれば要確認を優先する | [CLI](../src/InfraSpecKit.Cli/Program.cs) は編集種別をテキストだけに出す。下の実験を踏まえ、編集種別の JSON 出力を計画した |
| 帳票 | [Excel](../src/InfraSpecKit.Excel/ParameterSheet.cs) は同種の複数リソースを印刷範囲で分け、[HTML](../src/InfraSpecKit.Cli/Html/HtmlRenderer.cs) は設計書とテスト仕様書を生成する | 仕様書の生成だけではテストは実行されない。[印刷確認](workflow-acceptance.md#120-向けの印刷確認)は特定環境に限る |
| 入力と実測 | [事前検査](adr/0019-preflight.md)の後、保存 JSON と [ARM GET](../src/InfraSpecKit.Cli/Azure/ArmTest.cs) は[共通処理](../src/InfraSpecKit.Core/ResourceComparison.cs)で期待値と照合する | 事前検査では値を判定しない。実測は明示した Azure の対象と API 版に限る |
| レビュー | [設計差分](../src/InfraSpecKit.Core/DesignComparison.cs)、単回報告、[2回の結果の比較](../src/InfraSpecKit.Core/ResultComparison.cs)を分離。1.4.0 では比較 HTML に[今回の設定項目名](../tests/InfraSpecKit.Tests/ResultComparisonLabelTests.cs)を併記できる | 名前は判定に使わない。[配列や曖昧な対応](adr/0020-result-comparison.md)は比較不能のまま。CI での読み分けを次の演習候補とする |
| 配布と導入 | [公開時の検証](#140-の公開と比較レポートの検証)で Tool と単体版を6環境で照合。3種類のエージェント用に展開できる | 単体版の[正式対応](distribution.md#対応環境と制限)は Ubuntu 24.04 x64・Arm64。展開時に機能の対応履歴まで書き換わる |

### 導入例と対応履歴の版番号

Windows x64 で公開版の Tool と単体版（ともに `1.4.0+e35f79d`）を使用した。空の作業先で `skill install --agent codex --output demo` を実行し、`claude` と `copilot` も確認した。計6通りで、導入例の `dnx infraspeckit@1.4.0` は正しい一方、[タグ時点の本文](https://github.com/yomacky95/infra-spec-kit/blob/v1.4.0/.agents/skills/use-infraspeckit/SKILL.md)の「公開版 1.3.0 ではパスを使う」が「公開版 1.4.0 ではパスを使う」に変わり、比較機能の初出も 1.4.0 と表示された。実際には 1.3.0 から比較でき、1.4.0 から項目名を付けられる。

[展開処理](../src/InfraSpecKit.Cli/SkillInstaller.cs)は最初の dnx 例で見つけた版番号を本文全体で置換している。[導入テスト](../tests/InfraSpecKit.Tests/SkillInstallTests.cs)は dnx の版を確認するが、同じ数字を含む説明の保持を検査していない。[配布検査](../scripts/Test-SkillDistribution.ps1)も導入先、同梱例、上書き拒否を検査するだけではこの誤記を検出できない。[#147](https://github.com/yomacky95/infra-spec-kit/issues/147) で異なる版を使う回帰テストを追加する計画。

### 同じ不足パスでも必要な作業は変わる

同じ2形式で [widgets-retry.yaml](../samples/widgets-retry.yaml) と [カタログ](../samples/catalogs/widgets.catalog.yaml)のコピーを使った。設計の `expected.properties` に `comment` を追加し、カタログの `display` に `featureEnabled` の英語名だけを加えた。保護の再現にはテスト用の架空文字列 `token=hidden-value` を使った。

| 条件 | comment | featureEnabled | retryCount |
| --- | --- | --- | --- |
| comment が保護対象、英語名あり | REVIEW | UPDATE | ADD |
| 英語名の定義だけを取り除く | REVIEW | ADD | ADD |
| 最初の条件から comment の値だけを通常の文字列に変更 | ADD | UPDATE | ADD |

3条件で `catalog plan` は上表の違いを示し、`catalog coverage --format json` は同一の出力だった。いずれも4パス中3件不足、終了 1。公開版で `catalog plan --format json` を指定すると引数エラーで終了 2。[Storage](../samples/storage.yaml) と [編集後の widgets](../samples/reviewed-catalogs/widgets.catalog.yaml) は元の設計でそれぞれ7件・3件が充足し、両コマンドで終了 0。

[現行の CLI テスト](../tests/InfraSpecKit.Tests/CatalogPlanTests.cs)は `--format json` の拒否を検査している。#148 ではこの条件を専用スキーマの検査に置き換え、`--strict`、`--output`、`--azure` の拒否は維持する。現時点の main で Release ビルド（警告・エラーなし）、全544件のテスト、書式検査に合格した。

[編集種別の JSON 化 #148](https://github.com/yomacky95/infra-spec-kit/issues/148) と[配布検証 #149](https://github.com/yomacky95/infra-spec-kit/issues/149) は未実装。今回の再現は公開済みの Windows x64 用配布物と匿名サンプルに限り、クラウドへの接続や他 OS での再実行は行っていない。

## 1.4.0 の公開と比較レポートの検証

2026-12-24（日本時間） · [公開後の確認 #144](https://github.com/yomacky95/infra-spec-kit/issues/144) · [タグ実行](https://github.com/yomacky95/infra-spec-kit/actions/runs/51345687641) · [e35f79d](https://github.com/yomacky95/infra-spec-kit/commit/e35f79d002253c2065118d3cfc8c26bf7bd799ae)

- [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.4.0) の添付9件を取得し、公開ダイジェスト、タグ実行の成果物 `17668936242`、SHA256SUMS 全8件、マニフェスト、リリースノートを照合した。ソース ZIP のサンプル26件、プロバイダー定義とスキーマもタグと一致した。
- [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.4.0) の所有者とリポジトリ署名を確認した。署名を除く全59ファイルが検査済みパッケージと一致した。公開直後は版一覧とインストール先の反映に時間差があった。反映後に分離した環境で通常のグローバルインストールと `dnx` を試し、両方で `1.4.0+e35f79d` から始まる版を確認した。
- タグ実行で Windows、macOS、Ubuntu の各 x64・Arm64 で Tool と単体版の結果が一致した。公開後の起動確認は Windows x64 で行った。`dnx` の初回例は2件合格。公開した両形式で合格と意図した不一致、Excel・HTML、Skill の導入と上書き拒否を確認した。Azure 実測は行っていない。
- [比較演習](tutorial.md#不一致の件数が同じときに内訳を比べる)で「HTTPS の必須化」が新規、「Blob の匿名アクセス」が継続、追加確認 `TAG-001` が解消。継続合格5件、比較不能1件で終了 1。両形式の比較 HTML と JSON が一致し、JSON は専用スキーマに適合した。架空型では「容量」と未登録パスを確認した。

1.4.0 の `skill install` は導入例の版番号を本文全体で置き換えるため、1.3 系での制約が 1.4.0 にも適用されるように読める。1.4.0 では比較 HTML に項目名を付けられる。[README](../README.md#ai-エージェントで使う) に補足し、[リポジトリの手順](../.agents/skills/use-infraspeckit/SKILL.md)では機能の対応範囲を「1.3 系」「1.4 系」で表記した。公開済みの配布物は変更していない。

## 1.4.0 リリース準備

2026-12-23 · [準備と公開前検査 #142](https://github.com/yomacky95/infra-spec-kit/issues/142)

- 本体と同梱 README を 1.4.0 に合わせ、変更履歴に 1.3.0 からの更新方法と比較 HTML の表示規則を記載した。公開版の導入案内は両配布先の実物確認まで 1.3.0 を維持する。
- Windows x64 の Release ビルドは警告・エラーなし。544件のテスト、書式、依存台帳47件の照合に合格した。ローカルの Tool で同梱例の手順1〜5を実行し、解消1件と継続合格1件にそれぞれ設定項目名と元のパスが表示された。
- 配布検査で比較 HTML の本文をルート要素から読むように修正した。Storage の正常な例は通過し、設定値、値の別名、リソース名を個別に混入した検証用コピーは3件とも検出できた。
- マージ後の対象コミット、予行演習、旧版との互換性、公開前検査の結果と未確認範囲は #142 に記録する。タグの作成と公開は別途行う。

## 1.4.0 向けの比較レポート

2026-12-23 · [表示規則 #137](https://github.com/yomacky95/infra-spec-kit/issues/137) · [CLI と HTML #138](https://github.com/yomacky95/infra-spec-kit/issues/138) · [配布検証と演習 #139](https://github.com/yomacky95/infra-spec-kit/issues/139)

- [比較レポート](review.md#比較-html-に項目名を添える)は、任意のカタログから今回の設定項目名を取得する。[表示と判定の境界](adr/0020-result-comparison.md#今回の設計に基づく項目名)に従い、比較不能と追加確認には名前を付けない。パッケージの版、依存関係、証跡・比較 JSON の形式は維持した。
- Windows x64、.NET SDK 10.0.401 で開発版 `3f70384` を検証。Release ビルド、全544件、書式、47件の依存台帳の照合に合格。Tool と6種の単体版を生成して配布物を検査し、Windows x64 単体版と一時導入した Tool で[配布検査](distribution.md#検査モード)に合格した。
- 公開版 1.3.0（`7a2e240`）の Tool と単体版で前後の証跡を作成。Storage と widgets の各組で、新旧両形式のテキスト、[比較 JSON](../schemas/result-comparison.schema.json)、終了 1、カタログなし HTML の SHA-256 が一致した。開発版で項目名を加えても判定と証跡は変わらず、両形式の HTML も一致。Storage では新規・継続・解消が各1件、継続合格5件、比較不能1件。widgets では「容量」が新規、未登録の `featureEnabled` が継続合格。
- 旧版との実物比較は Windows x64 の匿名サンプルに限定。通常の CI は公開版を取得せず、Windows・macOS・Ubuntu の x64 と Arm64 で同一候補の両形式を検査する。Azure 実測、ブラウザーごとの目視確認、タグ作成と公開は含まない。

## 1.3.0 公開後の実装棚卸し

2026-12-23 · [計画 #136](https://github.com/yomacky95/infra-spec-kit/issues/136) · [1.4.0 以降のロードマップ](roadmap.md#140-以降の計画)

基準は [1.3.0 のタグ](https://github.com/yomacky95/infra-spec-kit/tree/v1.3.0) と [公開後の main](https://github.com/yomacky95/infra-spec-kit/commit/79c77494700fc6f4f9e58eded0051d53d9fd2aa2)。[差分](https://github.com/yomacky95/infra-spec-kit/compare/v1.3.0...79c77494700fc6f4f9e58eded0051d53d9fd2aa2)は利用者向け Skill と文書の10ファイル。C#・スキーマ・依存定義に変更はない。Skill は CLI に埋め込むため、公開版の `skill install` で得られる説明には、公開後に追記した比較手順が含まれない。

### 実装済みの範囲と境界

| 作業 | 実装と検証の根拠 | 現在の境界 |
| --- | --- | --- |
| 設計を記述・検証する | [仕様検証](../src/InfraSpecKit.Core/SpecificationValidator.cs)と[管理対象のテスト](../tests/InfraSpecKit.Tests/ManagementTargetTests.cs)。設計 1.0 の単一対象と 1.1 の複数対象を扱う | 未登録の型も基本検証できる。API 制約・表示・組織ルールは別の定義。任意の型を記述できても、任意のクラウドに接続できるわけではない |
| カタログを保守する | [編集計画と不足集計](../src/InfraSpecKit.Core/CatalogCoverage.cs)と[テスト](../tests/InfraSpecKit.Tests/CatalogEditPlanTests.cs)。`scaffold` でひな形を作り、`plan` で追加・修正・要確認を識別する | 編集種別はテキストのみ。`coverage` の JSON は不足パスを返す。表示名を付けても API の登録範囲は増えない |
| 設計とテスト仕様を読む | [Excel の設定表](../src/InfraSpecKit.Excel/ParameterSheet.cs)と[HTML](../src/InfraSpecKit.Cli/Html/HtmlRenderer.cs)。同じ種別の複数リソースを別の印刷範囲に分け、設計書とテスト仕様書を生成する | [印刷実績](workflow-acceptance.md#120-向けの印刷確認)は特定環境での確認。仕様書の生成では判定を実行しない |
| テストを準備・実行する | [事前検査](adr/0019-preflight.md)、[保存 JSON](../src/InfraSpecKit.Core/SnapshotBindings.cs)、[ARM GET](../src/InfraSpecKit.Cli/Azure/ArmTest.cs)。保存 JSON と実測は[共通の照合処理](../src/InfraSpecKit.Core/ResourceComparison.cs)を使う | `preflight` は値を照合しない。実測は明示した Azure の対象と API 版に限定し、[模擬応答](../tests/InfraSpecKit.Tests/ArmTestTests.cs)で検査する |
| 設計変更と判定を追う | [設計差分](../src/InfraSpecKit.Core/DesignComparison.cs)、[単回の報告書](../src/InfraSpecKit.Cli/Html/ReviewRenderer.cs)、[実行結果の比較](../src/InfraSpecKit.Core/ResultComparison.cs)を分離。`test --baseline` は旧設計、`compare-results` は2回の証跡を読む | [比較テスト](../tests/InfraSpecKit.Tests/ResultComparisonTests.cs)では対象変更・配列・取得失敗などを解消扱いしない。証跡だけで当時の設計や実行順は証明できない |
| CLI を配布・更新する | [タグ実行](https://github.com/yomacky95/infra-spec-kit/actions/runs/51301184474)で Tool と単体版を6環境で比較。[公開前検査](https://github.com/yomacky95/infra-spec-kit/issues/131)で旧6版と各137件、1.2.0 とも別途照合した | 単体版の正式対応は Ubuntu 24.04 x64・Arm64。従来の137件には 1.3.0 の比較操作を含まない。次版では新たに 1.3.0 を基準とした比較が必要 |

管理対象は [設計 1.1](adr/0008-management-targets.md) で Azure と試験用の `example` を扱う。既存プロバイダー内の型追加は引き続き YAML を優先する。実測は [ARM GET の制約](adr/0011-arm-get.md) に従い、リソースグループ直下の対象を個別に指定する。子リソースの自動探索や他クラウドの実測には対応していない。

### 公開版で再現した手作業

Windows x64 の公開単体版 `1.3.0+7a2e240`（先頭部分）で、タグの匿名サンプルだけを使った。変更した入力と出力はローカルの一時領域に置き、認証・クラウド接続は行っていない。

| 入力 | 今回の `test --report` に `--catalog samples/catalogs` を指定 | 同じ判定を含む `compare-results --report` |
| --- | --- | --- |
| [販売管理](../samples/targets.yaml)の [前回](../samples/offline/targets-drift.json) → [今回](../samples/offline/targets-next.json) | 「HTTPS の必須化」と元のパス | 新規の不一致は `/properties/supportsHttpsTrafficOnly`。日本語名は表示されない。新規・継続・解消・比較不能は各1件、継続合格は5件 |
| [架空型](../samples/widgets.yaml)の[保存 JSON](../samples/offline/widgets.json) → コピーで `capacity` だけを 0 から 10 に変更 | 「容量」と元のパス。`featureEnabled` は表示名なし | 新規の不一致は `/properties/capacity`。日本語名は表示されない。新規1件、継続合格1件 |

両例とも、今回の `test` が保存した証跡は表示指定の有無でバイト単位で一致した。比較 JSON は[スキーマ](../schemas/result-comparison.schema.json)に適合し、終了 1。1.3.0 の[比較コマンド](../src/InfraSpecKit.Cli/CompareResultsCommand.cs)には `--catalog` がなく、指定すると終了 2 で HTML は作られない。[単回の表示名解決](../src/InfraSpecKit.Core/ReviewPlan.cs)を活用し、[比較 HTML](../src/InfraSpecKit.Cli/Html/ResultComparisonRenderer.cs)で設計書を引き直す手間を減らせる。

別途、[変更後の架空型](../samples/widgets-retry.yaml)で `catalog plan` を実行した。編集前は `featureEnabled` と `retryCount` の ADD 2件で終了 1、[編集後](../samples/reviewed-catalogs/widgets.catalog.yaml)は0件で終了 0。`coverage --format json` は不足2件のパスを返すが、`plan --format json` は未対応で終了 2。編集指示を機械処理する候補の根拠とした。

## 2026-12-23 — 1.3.0 の公開と実行結果比較の検証

[#134](https://github.com/yomacky95/infra-spec-kit/issues/134) で [タグ実行](https://github.com/yomacky95/infra-spec-kit/actions/runs/51301184474) の公開物を確認した。対象は [7a2e240](https://github.com/yomacky95/infra-spec-kit/commit/7a2e2406cf81f9474b26bbb7c5ac7e1c867f6dff)。タグ実行では Windows、Ubuntu、macOS の各 x64・Arm64 で Tool と単体版の検査に成功した。

- [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.3.0) の所有者とリポジトリ署名を確認した。署名を除く全59ファイルが検査済みのパッケージと一致した。
- [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.3.0) から添付9件を取得し、公開ダイジェスト、タグ実行の成果物 `17648872129`、SHA256SUMS 全8件、マニフェストとリリースノートを照合した。ソース ZIP のサンプル26件もタグと一致した。
- Windows x64 の隔離環境で `dnx` から2件合格を確認した。グローバルツールと単体版で初回の合格、意図した不一致、Excel と HTML の出力、Skill の導入と上書き拒否を確認した。[比較演習](tutorial.md#不一致の件数が同じときに内訳を比べる)は新規・継続・解消・比較不能が各1件、継続合格5件で終了 1。両形式の JSON は一致し、スキーマに適合した。

公開後の起動確認は Windows x64 で行い、Azure 実測は行っていない。公開した 1.3.0 に同梱した Skill には今回追加した比較の案内は含まれない。[リポジトリの Skill](../.agents/skills/use-infraspeckit/SKILL.md) と[比較手順](review.md#前回と今回のテスト結果を比較する)を参照する。

## 2026-12-22 — 1.3.0 の公開準備

[#131](https://github.com/yomacky95/infra-spec-kit/issues/131) で本体と[同梱 README](../packaging/README.md) を 1.3.0 にそろえ、[変更履歴](../CHANGELOG.md) に実行結果の比較、YamlDotNet の更新、移行手順を記載した。同梱例では前回の不一致1件が解消し、もう1件は継続合格になることを確認できる。

初回の公開前検査で、比較専用の CSS が従来の HTML 設計書とテスト仕様書にも出力され、0.2.0 との帳票照合で差異を検出した。比較レポートだけに専用の CSS を追加し、既存帳票への混入と比較用の列幅・狭い画面向けの見出しをテストで確認する。

マージ後の対象コミット、旧版比較、予行演習と公開前検査の結果は #131 に記録する。両配布先で公開物を検証するまで、公開版の案内は 1.2.0 を維持する。

## 2026-12-22 — YamlDotNet の修正版への更新

[上流の修正版 18.1.2](https://github.com/YamlDotNet/YamlDotNet/releases/tag/v18.1.2) に 18.1.1 から更新した。[YAML 読み込み](../src/InfraSpecKit.Core/YamlReader.cs)は従来どおりイベント単位で処理する。マッピングをキーにした入力とアンカー付きの配列を `ISK103` で拒否する回帰テストを追加した。設計形式と CLI の変更はない。

4プロジェクトで 18.1.2 を確認し、推移的依存を含む NuGet の脆弱性照会で該当なし。YamlDotNet と libyaml の MIT 条文と著作権表示を確認し、[第三者告知](../THIRD-PARTY-NOTICES.md#yaml)の参照先を更新した。Release ビルド、全534テスト、書式、依存台帳47件、リリース手順の検査に成功した。公開済みの 1.2.0 にはこの更新を含まない。

## 2026-12-21 — 1.3.0 向けのテスト実行結果比較

1.2.0 の `diff` と `test --baseline` は設計の変更を扱い、過去の判定は読み込まなかった。テスト証跡には設定値や接続先がないため、同じ論理 ID とパスだけでは対象変更と修正を見分けられなかった。

- [#126](https://github.com/yomacky95/infra-spec-kit/issues/126) で既存の証跡と各時点の設計を照合する処理を Core に追加した。[ADR 0020](adr/0020-result-comparison.md) に対応付けの条件と、配列・保護項目・未記録を比較不能とする理由を記載した。
- [#127](https://github.com/yomacky95/infra-spec-kit/issues/127) で [`compare-results`](cli-reference.md#テスト実行結果の比較) を追加した。テキスト・JSON・日本語 HTML で変化を確認できる。既存のコマンドと証跡形式は維持した。
- [#128](https://github.com/yomacky95/infra-spec-kit/issues/128) の[演習](review.md#前回と今回のテスト結果を比較する)で新規・継続・解消・比較不能が各1件、継続合格5件になった。配布検査にも同じ演習と比較 JSON の照合を追加した。

Release ビルド、全532テスト、書式、依存台帳47件、リリース手順の検査に成功した。1.2.0 の Tool と単体版で保存した証跡も読み込めた。Azure は架空の対応表で確認し、実際の認証や通信は行っていない。入力と実行順は利用者が管理する。公開版は 1.2.0。

## 2026-12-21 — 1.2.0 の公開と実物検証

[公開準備 #122](https://github.com/yomacky95/infra-spec-kit/issues/122) 後、[タグ実行](https://github.com/yomacky95/infra-spec-kit/actions/runs/50799971708)（`6795ff3`）で6環境の検査と両配布先への公開が成功した。[#124](https://github.com/yomacky95/infra-spec-kit/issues/124) で公開物を取得し、利用手順を 1.2.0 に更新した。

- [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.2.0) の所有者と署名を確認し、署名を除く59ファイルが候補と一致した。[GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.2.0) の添付9件とリリースノートを候補と照合し、ソース ZIP のサンプルとプロバイダー定義27ファイルもタグと照合した。
- 公開後の実行確認は Windows x64 で行った。`dnx`、隔離したグローバルツール、単体版で Skill 導入、初回の2件合格、表示名の編集、Excel・HTML 出力、期待どおりの1件不一致を確認した。
- [チュートリアル](tutorial.md#2-設計レビュー用の資料を作る)のストレージ2件は印刷範囲が分かれ、Tool と単体版の証跡も一致した（合格6、不一致2、エラー0、除外1）。公開後はブックの構造を検査した。実際の Excel での印刷確認は[公開前の記録](workflow-acceptance.md#120-向けの印刷確認)を参照。Azure には接続していない。

## 2026-12-21 — 1.2.0 の公開準備

[#122](https://github.com/yomacky95/infra-spec-kit/issues/122) で本体と[同梱 README](../packaging/README.md) を 1.2.0 にそろえ、[変更履歴](../CHANGELOG.md) に Excel の印刷範囲、長文の表示と移行時の注意点を記載した。同梱例では業務データと監査ログを別ページで確認できる。

公開版の導入例は両配布先を確認するまで 1.1.0 を維持する。マージ後の対象コミット、旧版比較、予行演習と公開前検査の結果は #122 に記録する。

## 2026-12-21 — 1.2.0 向け Excel パラメーターシート

1.1.0 の設定表は同じ種別を縦に並べ、印刷時に種別名だけを繰り返していた。2件目の名前と値が別ページになる現象を再現した。設計理由は1セルに入り、長文の変更履歴は続きの行だけでは改訂を見分けにくかった。

- [#118](https://github.com/yomacky95/infra-spec-kit/issues/118) で種別単位のシートを維持し、リソースごとに印刷範囲を分けた。長い表は続きにも名前・論理 ID・管理対象と列見出しを載せる。[印刷の設計判断](adr/0007-excel-rendering.md)は Excel 出力層に限定した。
- [#119](https://github.com/yomacky95/infra-spec-kit/issues/119) で長文を段落に分け、変更履歴には一覧に戻れる番号と版または日付を添えた。白地で判別できるよう罫線と太字を使う。
- [#120](https://github.com/yomacky95/infra-spec-kit/issues/120) で [Excel から出力した PDF](workflow-acceptance.md#120-向けの印刷確認) とブックの内容を確認した。Release ビルド、全516テスト、書式、依存台帳47件、リリース手順の検査に成功。配布検査に2件の印刷範囲の照合を追加した。

YAML、カタログ、比較結果と CLI の指定方法に変更はない。極端に長い設定値は印刷時に見切れる場合がある。Azure には接続していない。公開版は引き続き 1.1.0。

## 2026-12-21 — 1.1.0 の公開と実物検証

[公開前検査 #114](https://github.com/yomacky95/infra-spec-kit/issues/114) を通過した `aaeb3cd` に `v1.1.0` を付け、[タグ実行](https://github.com/yomacky95/infra-spec-kit/actions/runs/50654960822) で全507テストと6環境の配布検査に成功した。両配布先の承認後に [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.1.0) と [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.1.0) から取得し、[#116](https://github.com/yomacky95/infra-spec-kit/issues/116) で公開版の案内を更新した。公開日は日本時間で記録した。

- 成果物 `17378435085` とリリースノート、添付9件、SHA256SUMS の8件を照合した。NuGet.org の所有者とリポジトリ署名を確認し、署名を除く59ファイルが候補と一致した。ソース ZIP のサンプルとプロバイダー定義27件もタグと一致した。
- Windows x64 で公開版の `dnx`、隔離したグローバルツール、単体版を実行した。初回の2件合格と、保存データのコピーを変えた1件合格・1件不一致、Excel と HTML、Skill の導入を確認した。
- [カタログの編集演習](tutorial.md#発展編-既存のカタログを手直しする)では追加候補が2件から0件に変わり、API 未登録は2件のまま。編集前後の3件合格とエビデンスが一致した。公開後の実行検査は Windows x64 に限り、Azure には接続していない。

## 2026-12-21 — 1.1.0 の公開準備

[#114](https://github.com/yomacky95/infra-spec-kit/issues/114) で本体と[同梱 README](../packaging/README.md) の版を 1.1.0 にそろえ、[変更履歴](../CHANGELOG.md) に `catalog plan` の用途、終了コードと 1.0.0 からの移行方法を記載した。同梱例ではひな形と編集後のカタログを同じ設計に対して検査する。

公開版の導入例は両配布先の実物を確認するまで 1.0.0 を維持する。マージ後の対象コミットで行う旧版比較と公開前検査の結果は #114 に記録する。

## 2026-12-21 — 設計変更からカタログの手直しまでの検証

[#108](https://github.com/yomacky95/infra-spec-kit/issues/108) で [widgets の編集演習](tutorial.md#発展編-既存のカタログを手直しする)と[編集前後の見本](catalog-format.md#設計変更後の手直し)を追加した。Codex・Claude Code・GitHub Copilot に展開した Skill から見本を参照できる。開発版では `catalog plan` を使用し、非対応版では `coverage` と既存の表示定義を照合する。

- Release ビルドと全507件のテストが成功した。同型複数件、別の型・API 版、機密指定を含む入力で、編集の重複や保護した子パスの露出がなく、再実行で入力に変更がないことを確認した。依存台帳47件、NuGet の脆弱性、書式、配布物のチェックサムも検査した。
- 発展編の8コマンドと[配布版の共通検査](distribution.md#検査モード)で、架空型の表示名不足が2件から0件に変わり、API 未登録は2件のまま。設計書と報告書の日本語名が対応し、保存 JSON の3件合格とエビデンスは編集前後で一致した。Storage は表示名不足0件、API 未登録4件だった。
- Windows x64、PowerShell 7.6.9、.NET SDK 10.0.401 で [`248bcdb`](https://github.com/yomacky95/infra-spec-kit/commit/248bcdb09bb80b81329c286d1c3cc87b84412aa7) の候補を生成し、ローカルフィードの dnx、隔離インストール、Windows x64 単体版で確認した。版番号は公開準備前の 1.0.0 のままなので、公開版 `8aacb9c` とコミットで区別した。
- [旧版比較](distribution.md#公開版との互換性)は 1.0.0 の31件と旧5版106件を両形式で実行し、計274件で差異なし。この範囲で移行は不要。旧版との比較は Windows x64 に限り、実機での帳票の目視、Azure 実測、各エージェントの会話動作は未確認。配布対象の確定後にそのコミットで再検査する。

## 2026-12-21 — 表示カタログの編集箇所を CLI で確認

[#107](https://github.com/yomacky95/infra-spec-kit/issues/107) で開発版に [`catalog plan`](cli-reference.md#表示カタログの編集箇所を確認する) を追加した。#106 の結果を使い、対象版ごとに追加・修正・要確認を区別する。該当版がない場合は理由だけを示す。入力の書き換えやクラウド接続は行わない。既存の `catalog coverage` は同じ集計から従来の形式で出力する。

架空型・Storage と複数対象、版の選択、保護対象、標準出力と標準エラー、入力の不変性を検査する6件を追加した。Release ビルドと全505件のテスト、書式、依存台帳47件、公開手順の検査が成功した。Tool と単体版の[共通検査](distribution.md#検査モード)にも終了 0・1・2 と非開示の検査を追加した。サンプル・チュートリアル・同梱 Skill を通した利用手順の検証は [#108](https://github.com/yomacky95/infra-spec-kit/issues/108) で扱う。

## 2026-12-21 — 表示カタログの編集箇所を分類

[#106](https://github.com/yomacky95/infra-spec-kit/issues/106) で、[帳票と同じ保護済みのパス](architecture.md#外部カタログの読み込み)を使う `CatalogEditPlan` を Core に追加した。表示定義の有無を帳票項目の内部に保持するため、カタログを再解析せずに追加と修正を区別できる。保護された不足項目は要確認とし、同じパスが重なる場合も対象の順序で結論が変わらないようにした。型未登録・API 版違いには編集案を出さない。

設計・カタログ形式 1.0 / 1.1、架空型と Storage、配列、複数対象、機密指定、無効な入力を含む10件を追加。Release ビルドと全499件のテスト、書式、依存台帳47件、公開手順の検査が成功した。既存の coverage JSON やスキーマは変更していない。ファイル更新とクラウド接続は行わず、CLI での一覧表示は [#107](https://github.com/yomacky95/infra-spec-kit/issues/107) に残した。

## 2026-12-21 — 公開版 1.0.0 との互換性比較

[#105](https://github.com/yomacky95/infra-spec-kit/issues/105) で[公開版との比較](distribution.md#公開版との互換性)に 1.0.0 を追加した。Windows x64、PowerShell 7.6.9、.NET SDK 10.0.401 で公開版 `8aacb9c` の保管済み nupkg の署名と ZIP の SHA-256 を再確認し、候補 `7fa3d97` を別途生成した。両方とも版は 1.0.0。比較元を候補に入れ替えた負のテストは Tool と単体版の両方でコミットの相違を検出した。

公開版 1.0.0 の31件に加え、0.2.0 から 0.6.0 までの既存5版106件も各形式で実行し、合計274件で差異なし。今回の範囲で移行は不要。保存 JSON とローカルの対応表を使い、ARM GET や他 OS での旧版比較は行っていない。Release ビルド、全489件のテスト、書式、依存台帳47件、候補のチェックサム検査が成功した。配布時には対象コミットで再実行する。

## 2026-12-21 — 1.0.0 の実装棚卸し

[計画 #104](https://github.com/yomacky95/infra-spec-kit/issues/104) の基準は [v1.0.0](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.0.0) と公開後の [main 15baf0c](https://github.com/yomacky95/infra-spec-kit/commit/15baf0cabaa7d84c3735bcfbec425bc5bc8f0d9c)。タグ以降の差分は同梱 Skill を含む文書8ファイルで、実装・テスト・スキーマに差分はない。以下は[構成](architecture.md)と[既存操作の回帰テスト](compatibility.md)に照らした範囲。

| 利用場面 | 1.0.0 でできること | 境界・残る作業 |
| --- | --- | --- |
| 導入と設計 | `init`、3種類のエージェントへの `skill install`、[設計形式](specification-format.md) 1.0 の単一対象と 1.1 の複数対象、任意型の `expected` | 管理対象の provider と実測の取得方法は別。任意の型を書けても任意のクラウドに接続できるわけではない |
| 検証と表示 | カタログなしの `validate`、[外部カタログ](catalog-format.md)による API 制約・組織ルール・表示定義、ひな形作成と表示名の不足検出 | 登録済みの英語名や仮名を修正するか、定義を追加するかは人が照合する |
| 帳票 | `render` で Excel・HTML の設計書と HTML テスト仕様書を生成。複数対象・同型複数件・変更履歴を表示 | [実機での確認](workflow-acceptance.md)では印刷時に対象の見出しが前ページに残る例がある |
| 構成テスト | `preflight` で入力をオフライン検査。`test` で[保存 JSON](offline-test.md)と[明示した ARM GET](azure-test.md)に共通の比較規則を適用 | 事前検査では実値を比較しない。実測は Azure パブリッククラウドのリソースグループ直下に限定 |
| レビュー | [HTML 報告書・エビデンス JSON](review.md)、`diff` と `test --baseline` による設計差分 | 過去のテスト結果同士の比較は未対応。エビデンスには設定値や実測値を保存しない |
| 配布 | .NET Tool と単体版を[6環境で照合](distribution.md#対応環境と制限)。単体版の正式対応は Ubuntu 24.04 の x64 と Arm64 | Windows・macOS の .NET 未導入環境は未確認。単体版の署名・公証は未対応。[旧版比較スクリプト](../scripts/Compare-Distribution.ps1)の比較元は 0.6.0 まで |

### 公開版で再現した編集作業

公開 ZIP の Windows x64 単体版でローカルのコピーだけを使った。クラウド接続なし。以下の不足数は `catalog coverage`、API 未登録数は `validate --strict` に対応する。

1. [widgets](../samples/widgets.yaml) と[部分カタログ](../samples/catalogs/widgets.catalog.yaml)では表示名が1件不足。設計の `expected.properties` に `retryCount: 3` を加えると3件中2件が不足し、終了 1。新しい場所への `catalog scaffold` は「容量」も含む3件すべてを仮名で出力し、同じ出力先への再実行は終了 2 で上書きを拒否した。
2. カタログのコピーで `display` に「機能の有効化」「再試行回数」を追加すると、表示名の不足は0件で終了 0。API 未登録は編集前後とも2件で終了 1。[保存 JSON](../samples/offline/widgets.json) に同じ設定値を加え、編集前後で報告書の日本語名が1件から3件に増えたこと、判定はともに3件合格でエビデンス JSON の SHA-256 が一致することを確認した。
3. [Storage](../samples/storage.yaml) と [samples/catalogs](../samples/catalogs) は表示名の不足が7件中0件、API 未登録が4件。[複数対象](../samples/targets.yaml)と[差異のある保存 JSON](../samples/offline/targets-drift.json)では6件合格・2件不一致・1件除外で終了 1 を再現した。

この結果から、[1.1.0 の計画](roadmap.md#110-以降の計画)では既存カタログの編集箇所を示す作業を優先した。着手前の公開 Issue に未解決の機能要望はなく、優先順はサンプルでの再現に基づく提案。

ローカルでは .NET SDK 10.0.401 で Release ビルド（警告・エラーなし）と全489件のテストが成功した。依存台帳47件、公開手順のスクリプト検査、書式を確認し、推移的依存を含む NuGet の脆弱性検査で該当はなかった。

## 2026-12-20 — 1.0.0 の公開と配布物の確認

[#93](https://github.com/yomacky95/infra-spec-kit/issues/93) で [タグ実行](https://github.com/yomacky95/infra-spec-kit/actions/runs/50638795674) の全12ジョブの成功と、公開した CLI の版 `1.0.0+8aacb9cafef957fd07f7c3b93991d338fc0fabb1` を確認した。

- [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.0.0) の本文と添付9件をタグ実行の成果物と照合した。マニフェストと SHA-256 が一致し、[ソース ZIP](https://github.com/yomacky95/infra-spec-kit/archive/refs/tags/v1.0.0.zip) の samples・providers 配下24ファイルもタグと一致した。
- [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.0.0) の掲載版と所有者 `yomacky95` を確認し、リポジトリ署名を検証した。署名を除く59ファイルがタグ実行の nupkg と一致した。
- Windows x64 で空のキャッシュの `dnx`、隔離したグローバルツール（.NET SDK 10.0.401）、公開 ZIP の単体版を別々に実行した。[チュートリアル](tutorial.md) の初期設計は2件合格、保存データ変更後は1件合格・1件不一致。複数対象では6件合格・2件不一致・1件除外で終了 1、保存データ修正後は9件合格で終了 0 になった。
- 3通りの実行方法でカタログの表示名、Excel、HTML、テスト仕様書、報告書、エビデンス、設計差分を確認した。Codex、Claude Code、GitHub Copilot 向け Skill の導入、同梱例の実行、既存ファイルの上書き拒否も確認した。

公開後の動作確認は SDK のある Windows x64 に限る。[6環境の照合と Ubuntu の .NET 未導入環境での検査](distribution.md#対応環境と制限)はタグ実行で行った。実 Azure への再接続は行っていない。

## 2026-12-20 — 1.0.0 の公開準備

[#92](https://github.com/yomacky95/infra-spec-kit/issues/92) で CLI の版、[同梱 README](../packaging/README.md#060-から更新する場合)、[変更履歴](../CHANGELOG.md) を 1.0.0 の候補にそろえた。0.6.0 から入力ファイルの変換は不要。公開版の導入例は両配布先の実物を確認する [#93](https://github.com/yomacky95/infra-spec-kit/issues/93) まで 0.6.0 を維持する。

| 項目 | 1.0.0 の判断と根拠 | 残る制限 |
| --- | --- | --- |
| #85 スキーマ | [参照先を分離](#2026-12-20--結果-json-の参照解決を分離)し、並列実行を繰り返して確認した | CLI の判定規則は変えない |
| #86 互換性 | [9操作の引数・入力・判定・理由コード・JSON・終了コード](compatibility.md)を維持する | 表示文言やセル位置は固定しない |
| #87 旧版比較 | [公開版5件の比較](#2026-12-20--060-との比較と単独の設計差分)で Tool・単体版の計212件が一致した | Windows x64 の実績。候補でも再実行する |
| #88 設計と報告 | [架空型と Storage](workflow-acceptance.md) で設計、帳票、差分、修正後の再検査を確認した | 目視確認は Excel と Edge |
| #89 Azure | [明示した対象の ARM GET](azure-test.md#受け入れ検査の記録)に限定する。0.6.0 で Storage 1件の合格・不一致を実測した | 複数対象と取得エラーは模擬応答。他クラウドの実測は対象外 |
| #90 配布 | [.NET 10 SDK での Tool と単体版](distribution.md#対応環境と制限)を6環境で照合する。単体版の正式対応は Ubuntu 24.04 x64・Arm64 | Windows・macOS の単体版は参考配布。両 OS の .NET 未導入環境は未確認。単体版の配布用署名・公証なし |
| #91 機密性・依存 | [疑似秘密と配布物の点検](#2026-12-20--公開前の機密情報と配布条件の点検)を実施し、依存は現行版を維持する | 自動検査ではバイナリ内部や過去の添付などを網羅できない |

リソース定義は YAML で拡張する。全リソース型の内蔵、Web UI、MCP は含めない。マージ後の対象 SHA、プレビュー、再検査結果と公開可否は #92 に記録する。タグと両配布先の承認は別途行う。

## 2026-12-20 — 公開前の機密情報と配布条件の点検

[#91](https://github.com/yomacky95/infra-spec-kit/issues/91) で [40e01ff](https://github.com/yomacky95/infra-spec-kit/commit/40e01ff818cb5c728c67270021b361fa9b2215ae) を基準に[公開前の確認](distribution.md#公開前の確認)を実施した。

- 同じ疑似秘密をカタログあり・なしで検査し、通常の項目には指定した表示名が反映されることも確認した。診断・標準エラー、Excel、HTML、テスト仕様書、差分、報告書、エビデンス、実 ID の既定非表示、数式化防止、HTML エスケープを含む Release の全489テストが成功した。
- 4プロジェクトの復元結果は台帳47件（製品32件、テスト専用15件）と一致した。推移的依存を含む NuGet の脆弱性照会と Dependabot の未解決通知は各0件。[更新案 #73 の保留理由](adr/0010-offline-test.md#2026-12-20-の更新判断)を記録し、依存は変更していない。
- 同じ Git ツリーの [CI 候補 750ab77](https://github.com/yomacky95/infra-spec-kit/actions/runs/50555691584) で SHA-256 と、Tool・全6 ZIP の README、本体ライセンス、第三者告知を照合した。Tool は .NET 10 を参照し、全 ZIP は SDK 10.0.405 で生成した .NET 10.0.16 を同梱する。RID ごとのランタイムパックの ID・版・MIT 表示を確認し、ライセンスと告知は各 ZIP とバイト単位で一致した。
- [公開版 0.6.0](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.6.0) のマニフェストも全6種が 10.0.16 で、[修正情報](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) と照合した範囲で再配布を要する問題は確認されなかった。手元の旧候補（10.0.12）は配布に使わない。
- Git 履歴116コミット、Issue・PR 本文やコメント、51件の PR のレビュー、完了済み Actions 132件のログと上記候補で Gitleaks の検出は0件。GitHub の非公開報告、Secret scanning、Push protection は有効で、未解決の Secret scanning 通知は0件。過去の添付、バイナリ内部、パターン外の個人情報は網羅していない。

この点検は 1.0.0 の公開判断には代用しない。[#92](https://github.com/yomacky95/infra-spec-kit/issues/92) で配布対象 SHA とその成果物を再検査する。

## 2026-12-20 — 単体版の対応範囲と署名の方針

[#90](https://github.com/yomacky95/infra-spec-kit/issues/90) で[6環境の実績と正式対応の条件](distribution.md#対応環境と制限)を整理した。Ubuntu 24.04（glibc 2.39）の x64・Arm64 は .NET 未導入のコンテナー内で SHA-256 の照合と展開から検査する。Windows・macOS は参考配布。配布用のコード署名・公証は未実施。

[152eba7](https://github.com/yomacky95/infra-spec-kit/commit/152eba7953456f0c87b5401e6373bfda15ae9aff) から SDK 10.0.401 で Tool と単体版6種（.NET 10.0.12）を生成し、マニフェストとチェックサムを照合した。Windows x64 の SDK 導入済み環境で、Tool と単体版の判定 JSON・終了コード6件、エビデンス4件が一致した。変更した ZIP を拒否する検査、Release の全488テスト、書式検査と依存台帳47件の照合が成功した。6環境の候補検査のコミットと結果は #90 の完了記録を参照。公開時には配布対象コミットで再実行する。

## 2026-12-20 — Azure 読み取り専用検査の範囲

[#89](https://github.com/yomacky95/infra-spec-kit/issues/89) で [ADR 0011](adr/0011-arm-get.md) に沿って[取得対象と検証記録](azure-test.md#受け入れ検査の記録)を整理した。Storage のサンプルは公式 GET 仕様で設定7項目とタグの存在確認を照合した。新しい型のための専用コードは追加していない。

CLI `0.6.0+d76ff38` で `Microsoft.Storage/storageAccounts` 1件（API 版 `2025-08-01`）を[実測](azure-test.md#azure-実測)した。初回は4件合格で終了 0、2回目は3件合格・1件不一致で終了 1。複数対象や取得失敗は模擬応答で確認した。

HTTP ハンドラーの生成処理を切り出し、実測用の設定で自動転送と Cookie が無効であることを検査した。模擬応答と保存 JSON で単一・複数対象の合格、不一致を照合し、対応表に不備がある場合は CLI 経由でも認証と送信が0回であることを確認した。Release の全488件（Azure 関連72件を含む）が合格。取得方法、判定規則、出力契約と依存関係に変更はない。

## 2026-12-20 — 設計から報告書までの受け入れ検査

[#88](https://github.com/yomacky95/infra-spec-kit/issues/88) の[再現手順と目視結果](workflow-acceptance.md)を記録した。新しい作業場所で架空型の表示名追加、Storage の部分・厳密検証と版不一致を確認した。単一対象と複数対象で保存データを修正すると、それぞれ8件、9件が合格し、設計差分は1件、8件のままだった。取得失敗は模擬応答で確認した。

[報告書テスト](../tests/InfraSpecKit.Tests/ReviewTests.cs)で表示名だけを変え、判定 JSON とエビデンスが変わらないことを確認した。Release の全482件が合格。Excel の印刷レイアウトと Edge で背景なしの表示と長い変更履歴を確認した。製品コード、スキーマ、依存関係に変更はない。

## 2026-12-20 — 0.6.0 との比較と単独の設計差分

[#87](https://github.com/yomacky95/infra-spec-kit/issues/87) で[旧版比較](distribution.md#公開版との互換性)に 0.6.0 を追加した。[#86 マージ後の e0e91c1](https://github.com/yomacky95/infra-spec-kit/commit/e0e91c189ba88e08f67e78e5038394d0f62ecbc4) から生成した候補を、Windows x64、SDK 10.0.401、PowerShell 7.6.9 で検査した。旧版は NuGet の署名と GitHub の ZIP の SHA-256、候補はマニフェストと全チェックサムを照合した。各版を別の場所に展開し、Tool のキャッシュを分離した。

| 公開版 | 公開コミット | .NET Tool 同士 | 単体版同士 |
| --- | --- | --- | --- |
| 0.2.0 | `4448651a00d2d7f93e3849412c35a5e3b1cce043` | 14件一致 | 14件一致 |
| 0.3.1 | `aa1b6813c8fdc7c6458397e4bd6abd49d58b99fd` | 17件一致 | 17件一致 |
| 0.4.0 | `87ddf9f3915ba1927bdb6967480bd09ef3b32dbe` | 24件一致 | 24件一致 |
| 0.5.0 | `f5b8846e9698cf4c061d1eafe84197a244bc79b1` | 25件一致 | 25件一致 |
| 0.6.0 | `d22e5af11bff5c6e3577f37b95fa77b628c8f2ac` | 26件一致 | 26件一致 |

合計212件で移行を要する差異はなかった。0.6.0 では `diff` が変更8件で終了 0、`test --baseline` が構成の不一致で終了 1。両者の設計情報は一致し、両版のエビデンスを新旧両方のスキーマで検証した。通常の配布検査にも[設計情報の照合](../scripts/Test-DesignDiffDistribution.ps1)を追加した。

同じ版番号でコミットの異なる旧版・候補を取り違えた4例と、取得元、結果、件数、変更内容などを変えた6例は拒否された。今回の検査は 1.0.0 の公開判定には流用せず、配布対象コミットで再実行する。

## 2026-12-20 — CLI 1.0 の互換性を明文化

[#86](https://github.com/yomacky95/infra-spec-kit/issues/86) で [CLI の9操作と入力・出力の契約](compatibility.md)を実装、スキーマ、回帰テストに対応付けた。カタログを指定しない場合も、設計内の配列キーの指定を検査することを CLI リファレンスに反映した。

Windows x64 の Release ビルドで、9操作を引数エラー、出力先の再利用、表示名の不足、明示的な除外など23通りで実行した。終了コードと標準出力・標準エラーの区別、機械向け標準出力のスキーマ適合を確認した。CLI、スキーマ、公開版の番号に変更はない。

## 2026-12-20 — 結果 JSON の参照解決を分離

[#85](https://github.com/yomacky95/infra-spec-kit/issues/85) で JsonSchema.Net 8.0.5 の [既定の参照先](https://github.com/json-everything/json-everything/blob/3520d7ac43e5c6c9b91abeac5af992eb82ffbf63/src/JsonSchema/BuildOptions.cs#L21) と[登録処理](https://github.com/json-everything/json-everything/blob/3520d7ac43e5c6c9b91abeac5af992eb82ffbf63/src/JsonSchema/SchemaRegistry.cs#L125-L141)を確認した。複数のテストが別々のスキーマを構築しても、既定では共有辞書に書き込む。

- Windows x64、SDK 10.0.401 で修正前の該当4件と全481件は直列・並列で各1回成功。別プロセスで同じ test-result スキーマの構築と正常な結果の評価を繰り返すと、直列2,000回は成功、最大16並列では2,000回ずつの3試行で12、11、28件が失敗した。ローカル参照の解決失敗と辞書の競合例外を確認した。レジストリを分けた同条件では全件成功した。
- [テスト用の読み込み](../tests/InfraSpecKit.Tests/TestSchemas.cs)では構築ごとにレジストリを作り、エビデンスと参照する結果スキーマだけは同じ登録先に置く。製品は判定結果をこれらのスキーマで検証しないが、設計・カタログ・プロバイダーの入力検証と整数判定でも共有辞書への書き込みを避けた。CLI の判定差は観測していない。
- 保存 JSON と模擬 ARM の結果を使い、単体とエビデンス内で正しい結果を受理し、全体・個別の不正な status を拒否する検査を追加。通常の並列設定で全482テストを5回実行し、すべて合格した。

## 2026-12-20 — 1.0.0 の公開条件の棚卸し

[main の ce43ce9](https://github.com/yomacky95/infra-spec-kit/commit/ce43ce99e31d6343ed0e4225372f5737e62fb403) を Windows x64、.NET SDK 10.0.401 で確認した。公開版 0.6.0 との差分は文書と利用者向け Skill の8ファイル。[M15 の公開条件](roadmap.md#m15--100-の公開条件)を [#85](https://github.com/yomacky95/infra-spec-kit/issues/85) から [#93](https://github.com/yomacky95/infra-spec-kit/issues/93) に分けた。以下は現行版の検査記録で、1.0.0 候補では改めて検査する。

- Release ビルドは警告・エラー各0件。初回の全481テスト中、Storage の `OfflineTestTests.FixturesProduceRepeatableResults` で `#/$defs/status` の参照解決に失敗。同一ビルドで再実行した5回は各481件合格。原因と影響範囲は未確定で [#85](https://github.com/yomacky95/infra-spec-kit/issues/85) に記録した。
- CLI で保存 JSON を各2回照合し、報告書・エビデンスの有無で結果 JSON が一致した。Storage 8件、架空型2件、キー付き配列6件が合格。複数対象は合格6件・不一致2件・除外1件で終了 1。4例で設計検証、事前検査、Excel・HTML 設計書とテスト仕様書の生成、出力 JSON のスキーマ適合を確認した。設計差分は8件で終了 0。不正な保存 JSON は終了 2。
- 書式、依存台帳47件、リリース手順の検査に合格。推移的依存を含む NuGet の脆弱性照会で該当なし。[依存更新 PR #73](https://github.com/yomacky95/infra-spec-kit/pull/73) のライセンス確認は現行版と分けて [#91](https://github.com/yomacky95/infra-spec-kit/issues/91) で扱う。
- 旧版比較の対象は 0.5.0 まで。[#87](https://github.com/yomacky95/infra-spec-kit/issues/87) で 0.6.0 と単独の diff を追加する。今回の Azure 確認はサンプル対応表の事前検査のみ。実測、帳票の目視、クリーン端末の確認、配布用署名・公証は実施していない。

## 2026-12-20 — 0.6.0 公開と配布物の検証

[公開後の確認 #83](https://github.com/yomacky95/infra-spec-kit/issues/83) で、[タグ実行の全12ジョブ](https://github.com/yomacky95/infra-spec-kit/actions/runs/50543652300)が成功し、両配布先の CLI が `0.6.0+d22e5af11bff5c6e3577f37b95fa77b628c8f2ac` を返すことを確認した。[導入例](../README.md#インストール)、[チュートリアル](tutorial.md)、利用者向け Skill、[変更履歴](../CHANGELOG.md#060) を公開版に合わせた。

- 公開前に同じコミットから Windows x64 で生成した .NET Tool と単体版を旧版と比較した。各形式で 0.2.0 と14件、0.3.1 と17件、0.4.0 と24件、0.5.0 と25件の判定やエビデンスが一致した。
- [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.6.0) の添付9件の SHA-256 と本文がタグ実行の成果物と一致した。ソース ZIP のサンプルなど25ファイルもタグと照合した。
- [NuGet.org](https://www.nuget.org/packages/infraspeckit/0.6.0) のリポジトリ署名を検証し、署名を除く59ファイルが GitHub の nupkg と一致した。空のキャッシュで `dnx` と隔離環境でのグローバルインストールを確認した。
- Windows x64 で公開版の `dnx` と単体版を実行した。初期サンプルは2件合格、保存値の変更で1件不一致、復元後に2件合格。Excel と HTML の表示名、Skill の導入と上書き拒否も確認した。
- [複数対象の例](tutorial.md#3-不一致を再現する)は合格6件、不一致2件、除外1件で終了 1、修正後は9件合格で終了 0。カタログの有無と配布形式を変えてもエビデンス JSON はバイト単位で一致した。

タグ実行では6環境で両形式を検査した。公開後の実行確認は Windows x64 に限り、Azure への接続は行っていない。Windows・macOS の .NET 未導入端末での検証と単体版の署名・公証は未実施。

## 2026-12-20 — 0.6.0 のリリース準備

[準備 Issue #81](https://github.com/yomacky95/infra-spec-kit/issues/81) で CLI と[同梱 README](../packaging/README.md) を 0.6.0 に更新した。[変更履歴](../CHANGELOG.md) に [#77 の機密項目と判定の検査](https://github.com/yomacky95/infra-spec-kit/issues/77)、[#78 の旧版比較と6環境での照合](https://github.com/yomacky95/infra-spec-kit/issues/78)、0.5.0 からの更新方法を記載した。既存の入力ファイルは変換不要。

- Windows x64、.NET SDK 10.0.401 で Release ビルドは警告・エラー各0件、全481テストに合格。依存台帳47件、書式、リリース手順の検査に合格し、推移的依存を含む NuGet の脆弱性照会で該当なし。
- GitHub の両配布先で必須承認者、バージョンタグの許可、管理者によるバイパスの無効化を確認した。

この段階では未公開。マージ後に[リリース手順](tag-release.md)に沿って旧版比較、公開前検査とプレビューを実施する。両配布先の実物を確認するまで公開版の導入例は 0.5.0 を維持する。

## 2026-12-20 — v0.6.0 に向けた旧版比較と配布形式の照合

[#78](https://github.com/yomacky95/infra-spec-kit/issues/78) で [旧版比較](distribution.md#公開版との互換性) を事前検査と表示名付きのテスト報告書に広げた。Windows x64、SDK 10.0.401、PowerShell 7.6.9 で、[#79](https://github.com/yomacky95/infra-spec-kit/pull/79) マージ後の `097797a` から生成した候補を照合した。公開版の ZIP は GitHub の SHA-256、nupkg は NuGet の署名、各 CLI はタグのコミットを検査した。

| 公開版 | .NET Tool | 単体版 | 追加で確認した内容 |
| --- | --- | --- | --- |
| 0.2.0 | 14件一致 | 14件一致 | Storage とキー付き配列の帳票 |
| 0.3.1 | 17件一致 | 17件一致 | 表示専用カタログ、Skill 導入と上書き拒否 |
| 0.4.0 | 24件一致 | 24件一致 | 設計・保存 JSON・Azure 対応表の事前検査 |
| 0.5.0 | 25件一致 | 25件一致 | カタログの版指定、表示名とエビデンス |

設計・カタログ 1.0 / 1.1 の代表例で、終了コード、診断、判定、理由、エビデンスに移行を要する差異は見つからなかった。同じ版番号でもコミットの異なる候補は比較前に拒否した。製品コード、スキーマ、公開版の案内は変更していない。

[配布検査](distribution.md#検査モード)で単体版とインストール版、`dnx` とインストール版の各組み合わせで6件の結果と4件のエビデンスが一致した。全481テスト、書式、依存台帳47件、配布物とリリース手順の検査に合格。NuGet の脆弱性照会では推移的依存を含めて該当なし。

6環境の照合結果は [CI](https://github.com/yomacky95/infra-spec-kit/actions/workflows/ci.yml) の各単体版ジョブで確認する。旧版との比較は Windows x64 に限る。Azure 実測、Windows・macOS の .NET 未導入端末、署名・公証は今回の検証範囲外。公開時には新しい版番号と配布対象コミットで検査を再実行する。

## 2026-12-20 — 保存 JSON と模擬 ARM の判定、機密項目の保護

[v0.6.0](https://github.com/yomacky95/infra-spec-kit/milestone/13) の棚卸しで、[既存の取得テスト](../tests/InfraSpecKit.Tests/ArmTestTests.cs)は Storage の正常系とキー付き配列で保存 JSON との一致を検査していた。[#77](https://github.com/yomacky95/infra-spec-kit/issues/77) で架空型の欠落・null・false・0・空文字列、配列の並び替え、機密項目の不一致、追加確認を同じ応答で照合した。null は存在確認に合格し、欠落は失敗する。認証と HTTP は模擬実装だけを使用した。

[カタログなしの検査](../tests/InfraSpecKit.Tests/ReviewTests.cs)では、同じ設計から重複キーの診断、事前検査、Excel、HTML、テスト仕様書、設計差分、テスト報告書とエビデンスを生成した。疑似秘密と保護対象の子キーを出力せず、通常項目と機密項目の変更を両方追跡できた。Windows x64 で Release ビルドと全481テストに合格。任意の文字列を秘密と識別できる保証はない。設計や識別子には実際の秘密を記載しない。

## 2026-12-20 — 0.5.0 公開と配布物の検証

[公開後の確認 #75](https://github.com/yomacky95/infra-spec-kit/issues/75) で、[タグの全12ジョブ](https://github.com/yomacky95/infra-spec-kit/actions/runs/50536683720)の成功と、両配布先から取得した CLI の版とコミット `0.5.0+f5b8846e9698cf4c061d1eafe84197a244bc79b1` を確認した。導入例、[チュートリアル](tutorial.md)、利用者向け Skill、[変更履歴](../CHANGELOG.md#050) を更新した。

- [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.5.0) の添付9件の SHA-256 がタグ実行の成果物と一致。公開本文と変更履歴の対象版、ソース ZIP のサンプルなど25ファイルも照合した。
- [NuGet.org](https://www.nuget.org/packages/infraspeckit/0.5.0) のリポジトリ署名を検証し、署名を除く59ファイルが GitHub の nupkg と一致した。インデックス反映後に空のキャッシュで `dnx` と隔離環境でのグローバルインストールに成功した。
- Windows x64 で公開版の `dnx` と単体版を実行。初期サンプルは2件合格、保存値の変更で1件不一致、復元後に2件合格。カタログの未登録は2件から0件になり、Excel と HTML に表示名が反映された。Skill の導入と上書き拒否も確認した。
- [複数対象の例](tutorial.md#3-不一致を再現する)は合格6件、不一致2件、除外1件で終了 1。報告書で「Blob の匿名アクセス」、追加確認 `TAG-001`、`network-monitor` 全体の除外を確認した。カタログの有無でエビデンス JSON がバイト単位で一致し、修正後は9件合格で終了 0。

Azure への接続は行っていない。単体版はタグ実行で6環境を検査し、公開後の実行確認は Windows x64 に限った。

## 2026-12-20 — 0.5.0 のリリース準備

[準備 Issue #72](https://github.com/yomacky95/infra-spec-kit/issues/72) で [#70 のテスト報告書改善](https://github.com/yomacky95/infra-spec-kit/issues/70) を含む CLI と[同梱 README](../packaging/README.md) を 0.5.0 に更新した。注文受付の保存 JSON を変更して、設計書の項目名から不一致をたどる例を追加した。[変更履歴](../CHANGELOG.md) にカタログの指定方法と移行手順を記載した。0.4.0 の入力ファイルは変換不要。

- Windows x64、.NET SDK 10.0.401 で Release ビルドは警告・エラー0件、全475テストに合格。依存台帳47件、書式、リリース手順を確認し、推移的依存を含む NuGet の脆弱性照会で該当なし。
- 両配布先で必須承認者、バージョンタグの許可、管理者によるバイパスの無効化を確認した。

この段階では未公開。[リリース手順](tag-release.md)に沿ってマージ後のコミットで旧版比較と公開前検査を行う。両配布先の実物を確認するまで公開版の導入例は 0.4.0 を維持する。

## 2026-12-20 — テスト報告書の設計項目名

[v0.5.0](https://github.com/yomacky95/infra-spec-kit/milestone/12) に向け、開発版の [`test --report`](review.md#設計項目名で確認する) にカタログの日本語名を追加した。設計書と同じ名前と元のパスを表示し、追加確認とリソース全体の除外を区別する。要件 ID の範囲はリソース単位。表示目的のカタログでは API 制約や組織ルールを検査しない。

- Windows x64 の Release ビルドは警告・エラー0件、全475テストに合格。依存台帳47件、書式とリリース手順を確認し、推移的依存を含む脆弱性照会で該当なし。
- 販売管理の例で6件合格・2件不一致・1件除外。公開済み 0.4.0 の単体版と開発版で、旧設計からの差分8件を含むエビデンス JSON が一致した。Chrome の幅 1,400px と 390px で「要確認」の表示を確認した。
- Azure 取得はテスト用の代替処理で、無効なカタログ指定では取得せず、有効な指定では1回だけ実行することを確認した。実際の Azure には接続していない。公開版の導入例は 0.4.0 のまま。

## 2026-12-20 — 0.4.0 公開と配布後の検証

[Release](https://github.com/yomacky95/infra-spec-kit/actions/runs/50525664913) の全ジョブが成功し、タグ `v0.4.0`（`87ddf9f`）の [.NET Tool](https://www.nuget.org/packages/infraspeckit/0.4.0) と[単体版](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.4.0) を公開した。[#68](https://github.com/yomacky95/infra-spec-kit/issues/68) で設計、保存 JSON、Azure 対応表の[事前検査](cli-reference.md#構成テストの事前検査)を公開版の利用例に追加した。

- タグ実行で6環境の単体版を検査した。同梱ランタイムは .NET 10.0.16。成果物 `17325215913` と GitHub Releases の添付9件、SHA256SUMS の8件、リリースノートを照合した。ソース ZIP のサンプルとプロバイダー定義24件がタグと一致した。
- NuGet.org の所有者と署名を確認し、署名を除く59ファイルが GitHub の nupkg と一致した。公開直後は `dnx` で版を取得できなかったが、再送せずに時間を置いて新規キャッシュでの起動と隔離したグローバル導入に成功した。
- Windows x64 で NuGet.org の `dnx` と GitHub の単体版を実行した。注文受付は初回2件合格、容量変更後も `preflight` は `ready`、`test` は1件不一致、復元後は2件合格。販売管理は事前検査で除外を検出し、比較は6件合格・2件不一致・1件除外、修正後は9件合格。Excel と HTML の日本語表示、設計差分8件、配列照合6件合格、3種類の Skill 導入と再導入拒否も確認した。
- 公開後の他 OS での再実行、Azure 実測、各エージェント上での自動選択は未確認。単体版の配布用コード署名と macOS 公証は未実施。

## 2026-12-20 — 0.4.0 のリリース準備

[v0.4.0](https://github.com/yomacky95/infra-spec-kit/milestone/11) の開発 Issue #57〜#60 が完了した。CLI の版と[同梱 README](../packaging/README.md) を 0.4.0 に更新し、[変更履歴](../CHANGELOG.md)に事前検査の使い方、未確認範囲と移行方法を記載した。設計・カタログ・保存 JSON・Azure 対応表の変換は不要。

- Windows x64、.NET SDK 10.0.401 で Release ビルドは警告・エラー0件、全469テストに合格。依存台帳47件、書式、リリース手順を確認し、推移的依存を含む NuGet の脆弱性照会で該当なし。
- NuGet.org と GitHub Releases について、GitHub の両環境で必須承認者、バージョンタグの許可、管理者バイパス無効を確認した。

この段階では未公開。[リリース手順](tag-release.md)に沿ってマージ後のコミットで旧版比較と公開前検査を行い、両配布先の実物を検証するまで公開版の導入例は 0.3.1 を維持する。

## 2026-12-20 — 事前検査の配布検証と旧版比較

[#60](https://github.com/yomacky95/infra-spec-kit/issues/60) で [配布検査](distribution.md#検査モード)に開発版の事前検査を追加し、[旧版比較](distribution.md#公開版との互換性)を 0.2.0 と 0.3.1 に対応させた。Skill は CLI の対応を確認してから事前検査を案内する。公開版の利用例は 0.3.1 のまま。

- Windows x64、.NET SDK 10.0.401、PowerShell 7.6.9。Release ビルドは警告・エラー0件。全469テスト、依存台帳47件、書式と公開手順の検査に合格。依存変更なし。
- 保存済みの公開版の NuGet 署名と Windows ZIP の SHA-256 を再確認。各タグの入力で .NET Tool と単体版を比較し、0.2.0 は14ケース、0.3.1 は17ケースで終了コード、診断、判定、エビデンスの差異なし。0.3.1 の表示名不足2件から0件への変化、API 未登録2件、帳票の表示名と値、3種類の Skill の導入先・再導入拒否を確認。同じ版番号の別コミットを拒否し、診断文だけの違いを許容してパス変更を検出した。
- 候補版の dnx、隔離したグローバル導入、Windows 単体版で事前検査9ケースのテキスト・JSON、終了 0/1/2、スキーマ、非開示、未実測を確認。架空型と Storage の保存値を各1か所変えると、両方とも `ready` の後に `test` で該当項目だけが `valueMismatch` になった。

旧版比較は Windows x64 の匿名サンプルに限定。Azure 実測、エージェント製品上での呼び出し、他 OS の旧版比較は行っていない。次は [0.4.0 のリリース準備](tag-release.md)。版更新後の配布対象コミットで再検査し、タグ作成と公開は別途承認を得る。

## 2026-12-20 — Azure 対応表のオフライン検査

[Issue #59](https://github.com/yomacky95/infra-spec-kit/issues/59) で開発版の [`preflight --azure`](azure-test.md#対応表のオフライン検査) を追加した。CLI の `ArmBindings` で実測前と同じ対応確認を行い、認証や取得には進まない。実 ID と入力内容を出さず、設計上の位置と定型の理由を返す。存在・権限・GET 応答の安全性は判定外。

- Release ビルドは警告・エラー0件。全469テスト、NuGet 台帳47件、公開手順のソース検査、書式検査に合格した。依存関係の変更はない。
- ダミーの複数対象や不正な対応表で事前検査の実測処理・認証・HTTP 呼び出しが0件になることを確認した。従来の `test --azure` の正常な GET と不備のある対応表の全件拒否もモックで確認した。
- Windows x64 でローカル作成した .NET Tool と単体版を、Azure CLI を PATH から外した環境で検証した。正常、API 版違い、子リソース、論理 ID 違い、キー重複、JSON 破損、ファイル欠落の7ケースでテキスト・JSON・終了コードが一致し、JSON はスキーマに適合した。

Azure 実測は行っていない。次は [#60 旧版比較と配布検証](https://github.com/yomacky95/infra-spec-kit/issues/60)。

## 2026-12-20 — 保存 JSON の事前検査

[Issue #58](https://github.com/yomacky95/infra-spec-kit/issues/58) で開発版に [`preflight --snapshot`](offline-test.md#保存-json-の事前検査) を追加した。`test` と同じ対応付けで、入力不備と意図的な除外を区別する。設計側の位置を示し、未知のキー・保存値・例外原文を出力しない。設計単体の操作と既存の `test` の判定・順序を維持した。

- Release ビルドは警告・エラー0件。全450テスト、NuGet 台帳47件、公開手順のソース検査、書式検査に合格した。依存関係の変更はない。
- Windows x64 でローカル作成した .NET Tool と単体版の7ケースでテキスト・JSON・終了コードが一致し、出力スキーマに適合した。架空の型の設定値だけを変更すると、両方で事前検査は終了 0、`test` は不一致で終了 1 となった。

次は [#59 Azure 対応表](https://github.com/yomacky95/infra-spec-kit/issues/59)。今回、Azure 実測と他 OS の配布検証は行っていない。

## 2026-12-19 — 設計 YAML の事前検査

[Issue #57](https://github.com/yomacky95/infra-spec-kit/issues/57) で開発版に [`preflight`](cli-reference.md#構成テストの事前検査) を追加した。[ADR 0019](adr/0019-preflight.md) に従い、認証・通信・値比較を行わず、`test` と共通の設計準備と JSONPath 解析を使う。[専用 JSON](../schemas/preflight.schema.json) では検査範囲と構成テスト未実施を明示する。

- Storage の例のコピーで `$..Owner` を指定すると、`validate` は終了 0、`preflight` は式の位置を示して終了 1、保存 JSON に対する `test` は従来どおり終了 2 になる。
- Release ビルドの警告・エラーは0件。全420テスト（新規26件）、NuGet 台帳47件、公開手順のソース検査、書式検査に合格した。依存関係の変更はない。
- Windows x64 でローカル作成した .NET Tool と単体版を比較した。架空の型、Storage、未対応の式、ファイル欠落でテキスト・JSON・終了コードが一致し、JSON はスキーマに適合した。公開版 0.3.1 には含まれない。

次は [#58 保存 JSON](https://github.com/yomacky95/infra-spec-kit/issues/58) と [#59 Azure 対応表](https://github.com/yomacky95/infra-spec-kit/issues/59) の対応確認。他 OS を含む配布検証と旧版比較は [#60](https://github.com/yomacky95/infra-spec-kit/issues/60) で扱う。

## 2026-12-19 — 1.0 に向けた実装確認

[計画 #56](https://github.com/yomacky95/infra-spec-kit/issues/56) で [1.0 までの順序](roadmap.md#10-のゴール)と[受け入れ条件案](requirements.md#10-の受け入れ条件)を整理した。公開タグ `v0.3.1` から `main` の `89208c7` までの差分は公開後の文書と Skill。CLI のソースに変更はない。以下は Windows x64 で後者を Release ビルドした結果。

| 付属サンプルでの確認 | 観測結果 |
| --- | --- |
| `storage.yaml` のコピーで `$.tags.Owner` を `$..Owner` に変更 | `validate` は終了 0。保存 JSON での `test` は7件合格、追加検査が `invalidOrUnsupportedPath` で終了 2 |
| 元の `storage.yaml` と `samples/catalogs` | `catalog coverage` は表示名7件すべてありで終了 0。`validate --strict` は API 定義の未登録4件（ISK406）で終了 1 |
| `test --snapshot` に対応する保存 JSON を指定 | Storage 8件、widgets 2件、旧設計を併用した keyed-arrays 6件がそれぞれ全件合格 |
| `targets.yaml` と `targets-drift.json`、次に `widgets.yaml` と `storage.json` | 前者は合格6件・不一致2件・除外1件で終了 1。後者は `invalidSnapshot` で終了 2 |

[追加検査](../src/InfraSpecKit.Core/ResourceComparison.cs)の式は比較時に評価する。[保存 JSON](../src/InfraSpecKit.Core/OfflineTest.cs)の対応確認は比較処理に含まれ、[Azure 対応表](../src/InfraSpecKit.Cli/Azure/ArmBindings.cs)は認証前に照合する。正しい対応表で実測せずに終了する操作はない。このため [v0.4.0](https://github.com/yomacky95/infra-spec-kit/milestone/11) は既存の検査を共有するオフライン事前検査から始める。次は [#57](https://github.com/yomacky95/infra-spec-kit/issues/57)。今回は計画のみで CLI・入力形式・依存関係は変更していない。

Release ビルドは警告・エラーともに0件。全394テスト、NuGet 台帳47件の照合、公開手順のソース検査、書式検査に合格した。Azure 実測、公開物の再取得、他 OS の配布検査は今回実施していない。

## 2026-12-14 — 0.3.1 公開

[タグ v0.3.1 のリリース](https://github.com/yomacky95/infra-spec-kit/actions/runs/49138749066)が成功した。[PR #53](https://github.com/yomacky95/infra-spec-kit/pull/53) と [#54](https://github.com/yomacky95/infra-spec-kit/pull/54) を含むコミット `aa1b681` から [.NET Tool](https://www.nuget.org/packages/infraspeckit/0.3.1) と [単体版](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.3.1) を公開した。

- タグの CI で6環境の検査に合格した。同梱ランタイムは .NET 10.0.16。成果物 `16686463512` のハッシュ・版・コミットを確認し、GitHub Releases の添付9件、SHA256SUMS の8件、リリースノートを照合した。NuGet.org の所有者と署名を確認し、署名を除く59ファイルが一致した。
- 公開後に Windows x64 で NuGet.org の `dnx` と GitHub Releases の単体版を実行した。両方で Codex、Claude Code、GitHub Copilot 向けの導入、Excel と HTML の日本語表示、同梱の構成テスト8件合格を確認した。注文受付の例は初回2件合格、変更時1件不一致、復元後2件合格。表示カタログの未編集2件も確認した。
- 公開版での各エージェントの自動選択、Azure 実測、他 OS での公開後の再実行は未確認。配布用のコード署名と macOS 公証は未実施。

## 2026-12-14 — プロジェクトへの Skill 導入（公開前の検査）

[`skill install`](cli-reference.md#プロジェクトに-skill-を導入する) で Codex、Claude Code、GitHub Copilot のいずれかを選び、手順・入力スキーマ・ストレージの資料をローカルに導入できる。既存の同名フォルダーは保護する。公開済み 0.3.0 の機能には含まれない。

- .NET SDK 10.0.401 の Release ビルドは警告・エラー0、394テスト合格。変更した C# の書式と Skill のメタデータを検査した。依存パッケージの変更なし。
- ローカルの Tool と単体版6種を作成。Windows x64 で Tool（dnx・隔離したグローバル導入）と単体版の配布検査を実施し、3種類の導入先と同梱 JSON の照合を確認した。対話端末では Copilot を番号で選択して導入した。
- 導入先の Skill を指定した試行で、日本語の要件から YAML・Excel・HTML を作成。Azure の公式資料を参照し、リソース名の未確定と `kind` の不足を確認した。確認はエージェントの手順であり、CLI の基本検証に ARM 定義の取得は追加していない。
- 各製品での自動選択、他 OS での実行、Azure 実測、外部公開は未実施。次は各製品での呼び出しとリリース前の配布確認。

### 0.3.1 リリース前の追加検査

[PR #53](https://github.com/yomacky95/infra-spec-kit/pull/53) で Linux の配布検査をホストと同じ UID・GID で実行するようにし、コンテナが作成したファイルの後片付けを含めて6環境で合格した。Windows ではローカルで導入を繰り返すと一時フォルダーの移動時にアクセス拒否が35回中3回発生した。導入先が存在しない場合に限り Windows の移動処理を最大4回再試行するよう変更し、150回の導入に成功。Release ビルド、394テスト、書式検査にも合格した。

## 2026-12-14 — 0.3.0 公開

[タグ v0.3.0 のリリース](https://github.com/yomacky95/infra-spec-kit/actions/runs/49129591287)が成功した。コミット `335588c` の [.NET Tool](https://www.nuget.org/packages/infraspeckit/0.3.0) と [単体版](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.3.0) を公開した。[Milestone v0.3.0](https://github.com/yomacky95/infra-spec-kit/milestone/10) は4件完了でクローズ。[#51](https://github.com/yomacky95/infra-spec-kit/issues/51) で公開後の案内を更新した。

- GitHub Releases の添付9件のハッシュ、SHA256SUMS の8件、版・コミット・リリースノートを照合した。NuGet.org の署名検証に成功し、署名を除く59ファイルが GitHub の nupkg と一致した。タグのソース ZIP 内のサンプルとプロバイダー定義23件も確認した。
- Windows x64 で公開版の .NET Tool（`dnx`）と単体版を使い、初回2件合格、容量変更で1件不一致、復元後2件合格を確認。注文受付の表示名は不足2件から1件、0件となり、Excel と HTML で編集結果を確認した。表示名が揃った後も API 未登録は2件。
- 両形式で販売管理の不一致2件と除外1件、再テスト9件合格、設計差分8件、配列のキー照合6件合格を確認した。Azure には接続していない。
- タグの CI で単体版は6環境すべての検査に合格した。同梱ランタイムは .NET 10.0.16。公開後の再実行は Windows x64 のみ。Windows・macOS の .NET 未導入端末での検証、配布用コード署名、macOS の公証は未実施。

## 2026-12-14 — M11 0.3.0 配布候補の受け入れ

[#45](https://github.com/yomacky95/infra-spec-kit/issues/45) で [同梱 README](../packaging/README.md#注文受付の設定に表示名を付ける) と[変更履歴](../CHANGELOG.md)を準備した。公開版の案内は両配布先の確認まで 0.2.0 を維持する。[公開時の手順](tag-release.md)を参照。

### 0.2.0 との互換性

Windows x64 で NuGet.org の 0.2.0 の署名と GitHub Releases の ZIP の SHA-256 を確認した。[比較スクリプト](distribution.md#公開版との互換性)で Tool と単体版それぞれについて、公開版 `4448651` と候補 `7142530` にタグ v0.2.0 のサンプルを入力した。

- 設計 1.0 / 1.1 とカタログ 1.0 は変更不要。検証9件と保存 JSON 比較5件の診断・判定・終了コード 0 / 1 / 2 が一致した。差分を含むエビデンスも一致し、各 JSON は両版のスキーマに適合した。
- Storage Account とキー照合を使う配送先の2例で、Excel のシート名・セル位置・値、HTML 設計書とテスト仕様書の内容が一致した。全入力、Excel の書式やバイト単位の一致、目視でのレイアウト確認は対象外。
- 新コマンドとカタログ 1.1 は 0.2.0 では使えない。API 制約の検証と表示名の確認は独立している。旧版との共用には形式 1.0 を使う。

### 配布検査

- .NET SDK 10.0.401 で Release 再ビルドは警告・エラー0、385テスト合格。書式、依存台帳47件、各配布形式の製品依存32件と告知を照合した。NuGet の脆弱性検査、取得済み Git 履歴と候補の Gitleaks 検査で検出なし。
- ローカルで Tool と6 ZIP（ランタイム 10.0.12）を生成し、8件の SHA-256 とリリースノートを確認した。Windows x64 の `dotnet dnx`、隔離したグローバル導入、単体版で[注文受付の手順](distribution.md#注文受付の帳票を試す)を実行した。
- 表示名の不足は編集前2件、編集後0件。注文受付と Storage Account の API 未登録件数は2件と4件。Excel・HTML の表示名と値、機密項目のマスキングと子キーの非表示を確認した。Azure 接続は行っていない。自動保護の対象外となる独自の項目には別途機密指定が必要。

単体版の [CI 検査範囲](distribution.md#対応環境と制限)は Linux、Windows、macOS の x64 / Arm64。Linux では .NET 未導入のコンテナーを使用する。Windows と macOS は .NET 未導入端末での動作は未確認。配布用のコード署名と macOS の公証は未実施。

## 2026-12-14 — M11 カタログの表示名の不足確認

[#44](https://github.com/yomacky95/infra-spec-kit/issues/44) で [`catalog coverage`](cli-reference.md#表示名の不足を確認する) を追加した。帳票の日本語名を provider・リソース型・API 版別に集計し、テキストと [JSON](../schemas/catalog-coverage.schema.json) で報告する。[ADR 0018](adr/0018-catalog-coverage.md) に判定条件を記録した。

- Release ビルドは警告・エラー0、385テスト合格。書式、リリース手順、依存台帳47件を確認した。依存の変更はない。
- Windows x64 で注文受付のひな形、1項目の編集例、表示定義済みのサンプルを試し、不足2件・1件・0件と終了コード1・1・0を確認した。入力エラーは終了2。配布形式別の検査にも未編集と設定済みのケースを追加した。
- 公開版 0.2.0 と開発版で Storage Account、架空の型、ポリシー違反、複数管理対象の `validate` を比較した。カタログなし・部分・厳密の計12通りで診断 JSON と終了コードが一致した。
- 公開版 0.2.0 は新コマンドに未対応。次は [#45 導入手順と両配布形式の検証](https://github.com/yomacky95/infra-spec-kit/issues/45)。

## 2026-12-13 — M11 設計から表示カタログを生成

[#43](https://github.com/yomacky95/infra-spec-kit/issues/43) で [`catalog scaffold`](cli-reference.md#表示カタログのひな形を生成する) を追加した。設計 1.0 / 1.1 から provider・型・API 版別に表示カタログ 1.1 を生成する。[ADR 0017](adr/0017-catalog-scaffold.md) にパスの取り出し方と制限を記録した。

- Release ビルドは警告・エラー0、372テスト合格。書式、リリース手順、依存台帳47件を確認した。依存の変更はない。
- Windows x64 で注文受付のひな形を生成し、表示名を編集して Excel・HTML に反映した。複数管理対象のサンプルは3リソースから2ファイルになり、2つのストレージで共通する項目は1回だけ出力した。配布検査にも生成と再読込を追加した。
- 不正な配列で読込ライブラリが例外を返すケースを構文エラー ISK101 として扱い、出力を残さないことを確認した。公開版 0.2.0 はこのコマンドに未対応。次は [#44 表示名の不足確認](https://github.com/yomacky95/infra-spec-kit/issues/44)。

## 2026-12-13 — M11 表示定義だけのカタログ

[#42](https://github.com/yomacky95/infra-spec-kit/issues/42) で[カタログ形式 1.1](catalog-format.md#表示名だけで始める)を追加した。Core が読み込むスキーマで `display` があるときに `properties` の省略を許可する。形式 1.0 とカタログの選択規則は維持した。[ADR 0016](adr/0016-display-only-catalogs.md)を参照。

- Release ビルドは警告・エラー0、359テスト合格。書式、リリース手順、依存台帳47件を確認した。依存の変更はない。
- Windows x64 で注文受付と Storage Account の Excel・HTML 設計書・テスト仕様書を生成した。表示定義だけの場合、部分検証ではそれぞれ2件・7件の未登録パスを報告し、厳密検証では同じ各パスに ISK406 を返した。
- 公開版 0.2.0 の Windows x64 単体版と開発版で、Storage Account・架空の型・組織ルール違反の3例をカタログなし・形式 1.0 の部分検証・厳密検証で比較した。9通りで診断 JSON と終了コードが一致した。
- 公開版 0.2.0 はカタログ形式 1.1 に未対応。次は [#43 表示カタログのひな形生成](https://github.com/yomacky95/infra-spec-kit/issues/43)。

## 2026-12-13 — 0.2.0 公開と次版の計画

[タグ v0.2.0 のリリース](https://github.com/yomacky95/infra-spec-kit/actions/runs/49091775369)が成功し、コミット `4448651` の [.NET Tool](https://www.nuget.org/packages/infraspeckit/0.2.0) と [GitHub Releases の配布物](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.2.0) を確認した。[Milestone v0.2.0](https://github.com/yomacky95/infra-spec-kit/milestone/9) は4件完了でクローズ。

- [#41](https://github.com/yomacky95/infra-spec-kit/issues/41) で、[タグ作成前の準備と公開直後の文書更新](tag-release.md)を規約化。README、チュートリアル、利用者向け Skill、変更履歴を公開版に合わせた。公開済みのタグと配布物は変更していない。
- Windows x64 で公開版の `dnx` と単体版を使い、初回2件合格、容量変更で1件不一致、復元後2件合格を確認。タグのサンプルで Excel・HTML、販売管理の不一致2件と除外1件、再テスト9件合格、キー照合6件合格を確認した。Azure 接続は不要。ほかの OS での公開後の手順再実行は未確認。
- 次は [0.3.0 の計画](roadmap.md)に沿って [#42 表示定義だけのカタログ](https://github.com/yomacky95/infra-spec-kit/issues/42) から着手する。

## 2026-12-13 — M10 0.2.0 配布候補の受け入れ

[#34](https://github.com/yomacky95/infra-spec-kit/issues/34) で公開版 0.1.0 と 0.2.0 候補の互換性を確認した。以下はタグ作成前の記録。

### 旧版からの移行

Windows x64 で [0.1.0](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.1.0) の ZIP を配布元の SHA-256 と照合し、NuGet.org から取得したパッケージも検査用のものと一致した。[比較スクリプト](distribution.md#公開版との互換性)で両形式それぞれについて公開版 `0a592cd` と候補 `e79ebf8` を比較した。

- Storage Account、架空の型、複数管理対象、不正な設計、ファイル欠落を含む検証6件と保存 JSON テスト4件で、標準出力の JSON と終了コード 0・1・2 が一致した。設計差分を含むエビデンスも一致し、診断・判定・エビデンスは両版のスキーマに適合した。
- 確認した設計 1.0 / 1.1 は変更不要。新しい `arrayMatching` は 0.1.0 では使用できない。利用時は新しい診断コード・判定理由・差分区分を扱えるよう、後続処理も 0.2.0 のスキーマに更新する。全入力の互換性や帳票のバイト一致までは保証しない。

### 配布形式別の結果

- ローカルでは .NET SDK 10.0.401 で Release ビルドの警告・エラー0、339テスト成功。書式、依存台帳47件、各配布形式の製品依存32件と告知を確認し、NuGet 脆弱性検査で該当なし。取得済み Git 履歴と候補の Gitleaks 検査で検出なし。
- 同一コミットから Tool と6 ZIP（同梱ランタイム 10.0.12）を生成した。SHA-256 計8件とリリースノートを確認し、ソースツリー外で `dotnet dnx`、隔離したグローバル導入、Windows x64 単体版を検査した。Azure に接続していない。

[PR の CI](https://github.com/yomacky95/infra-spec-kit/actions/runs/49090078209) はマージ検証用コミット `259aa8d` で8ジョブ成功。[配布候補の生成とプレビュー](https://github.com/yomacky95/infra-spec-kit/actions/runs/49090078209/job/151004713554)で Tool の両導入方法と、6 ZIP に同梱されたランタイム 10.0.16 を確認した。ローカルとはビルド環境が異なるため、チェックサムは成果物ごとに照合する。

| 単体版 | 検査環境 | 結果 | .NET 未導入での実行 |
| --- | --- | --- | --- |
| linux-x64 | Ubuntu 24.04 コンテナー | 合格 | 確認済み |
| linux-arm64 | Ubuntu 24.04 コンテナー | 合格 | 確認済み |
| win-x64 | Windows Server 2025 | 合格 | 未確認 |
| win-arm64 | Windows 11 Arm | 合格 | 未確認 |
| osx-x64 | macOS 15 Intel | 合格 | 未確認 |
| osx-arm64 | macOS 15 Arm | 合格 | 未確認 |

単体版の配布用コード署名と macOS の公証は未実施。PR の成果物は検証専用。次はマージ後に [Release の手動プレビュー](tag-release.md) で main の候補を確認し、タグを作成するかを判断する。

## 2026-12-13 — M10 配列の照合規則と設計レビュー

- [#33](https://github.com/yomacky95/infra-spec-kit/issues/33) で Excel・HTML 設計書とテスト仕様書に照合対象、キー名、順序の扱いを追加した。[`diff` と `test --baseline`](review.md#配列の差分を確認する) で同じ規則を使い、規則の変更は `area: arrayMatching` として区別する。[ADR 0015](adr/0015-array-matching.md) とエビデンススキーマを更新した。
- Windows の Release ビルドは警告・エラー0、339テスト成功。書式、依存台帳47件、リリース手順を確認した。匿名の配送先サンプルで差分は容量変更の1件、保存 JSON の比較は6件合格。HTML と JSON の設計差分が一致し、照合キーの実値を含まないことを確認した。実環境には接続していない。
- 依存と公開版 0.1.0 に変更なし。次は [#34 互換性と配布検証](https://github.com/yomacky95/infra-spec-kit/issues/34)。

## 2026-12-13 — M10 配列のキー照合

- [#32](https://github.com/yomacky95/infra-spec-kit/issues/32) で設計 1.0 / 1.1 に任意の [`arrayMatching`](specification-format.md#配列のキー照合) を追加。設計にある配列を一意の文字列キーで照合し、未指定の配列は添字順を維持する。入力・診断・結果スキーマと [ADR 0015](adr/0015-array-matching.md) を更新した。
- Windows の Release ビルドは警告・エラー0、328テスト成功。書式、依存台帳47件、リリース手順の検査に成功。保存 JSON と ARM GET モックで同じ判定を確認し、実環境には接続していない。配列の並べ替え、値の変更、実測キーの重複でそれぞれ終了 0・1・2 を再現。照合キーの実値は帳票と判定に含めない。
- 依存と公開版 0.1.0 に変更なし。新旧設計の差分は引き続き添字順。次は [#33 差分と帳票への照合規則の反映](https://github.com/yomacky95/infra-spec-kit/issues/33)。

## 2026-12-13 — M10 初期ファイルの生成

- [#31](https://github.com/yomacky95/infra-spec-kit/issues/31) の [`init`](cli-reference.md#初期ファイルの生成) を追加。CLI に同梱した架空の設計 1.1 と保存 JSON から、カタログやクラウド接続なしで検証・帳票・構成テストを試せる。既存の入力形式、スキーマ、依存、公開版 0.1.0 は変更していない。
- Windows の Release ビルドは警告・エラー0、292テスト成功。空の作業先で引数なしの初期生成、HTML、2件合格、値を1つ変更した不一致（終了 1）、再生成の拒否（終了 2）を確認。書式、依存台帳47件、Skill の形式も検査した。
- .NET Tool と単体版の共通の配布検査に初期生成から保存 JSON 比較までを追加。初期ファイルは新規または空のローカルディレクトリ専用。次は [#32 配列のキー照合](https://github.com/yomacky95/infra-spec-kit/issues/32)。

## 2026-12-13 — 0.1.0 公開と次版の計画

- [手動 CI](https://github.com/yomacky95/infra-spec-kit/actions/runs/49079400511) で検証した `0a592cd` の成果物を [NuGet.org](https://www.nuget.org/packages/infraspeckit/0.1.0) と [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.1.0) で公開。GitHub の添付9件は検証済み候補と SHA-256 が一致。単体版の配布用署名・公証と Windows・macOS の .NET 未導入端末での確認は未実施。
- [導入手順](../README.md)、[チュートリアル](tutorial.md)、[利用者向け Skill](../.agents/skills/use-infraspeckit/SKILL.md) を公開版に合わせた。Windows で公開タグのサンプルと NuGet 版を使い、dnx と隔離したグローバル導入を確認。最初の8件合格、不一致2件と除外1件、修正後の9件合格を再現した。
- Release ビルドは警告・エラー0、280テスト成功。配布手順の検査、書式検査、依存台帳47件の照合、Skill の形式検査に成功。CLI・スキーマ・依存の変更なし。次は [0.2.0 の計画](roadmap.md) の [#31 初期ファイルの生成](https://github.com/yomacky95/infra-spec-kit/issues/31)。

## 2026-12-13 — ソース公開と脆弱性の非公開報告

- ソースコードを Public に変更。[非公開報告](../SECURITY.md)を有効化し、公開ページの報告ボタンと未ログイン時のサインイン画面への遷移を確認した。報告は送信していない。Secret scanning、Push protection、Dependabot alerts、Dependabot security updates は有効。
- 公開前に `684b229` の[手動 CI](https://github.com/yomacky95/infra-spec-kit/actions/runs/49071067670)で8ジョブと280テストが成功。[プレビュー](https://github.com/yomacky95/infra-spec-kit/actions/runs/49071431628)は成功し、両公開ジョブはスキップされた。取得した候補のハッシュ、配布文書、Windows での dnx・グローバル導入・単体版を確認した。
- 次はブランチとタグの保護、[配布環境と Trusted Publishing](release.md) の設定、署名・公証と対応環境の判断。配布対象のコミットで手動 CI とプレビューを再実行する。タグ作成、NuGet.org 送信、GitHub Releases 公開は未実施。

## 2026-12-13 — タグからのリリースと配布先別の承認

- [ADR 0014](adr/0014-tag-release.md) に従い、安定版の新規タグで CI とプレビューを開始し、その後で配布先ごとの承認を求める。[現行手順](tag-release.md) では手動実行は main の予行演習に限定する。アプリの版と NuGet 依存は変更していない。
- Windows で Release ビルドは警告・エラー0、280テスト成功。書式、依存台帳47件、actionlint 1.7.12 と公開条件の検査が成功。既存の v0.1.0 のタグ、配布物、両環境の承認記録で読み取り専用の照合を行った。新規タグでの起動と承認後の実配布は未実施。

## 2026-12-13 — M9 リリース自動化

- [#10](https://github.com/yomacky95/infra-spec-kit/issues/10) の後続として、[配布手順](release.md)と [ADR 0013](adr/0013-release.md) を追加。手動 CI で検証した同じファイルをプレビューし、承認済みの配布先にだけ送信する。既定は読み取り専用。README と同梱手順に公開後のインストール例を追加。
- Windows の Release ビルドは警告・エラー0、280テスト成功。書式検査、依存台帳47件の照合、actionlint 1.7.12 で両ワークフローの検査に成功。オフラインで実行元・承認・タグ・改変検出、GitHub 応答を模擬したプレビューを確認。NuGet 依存の変更なし。
- NuGet.org で `infraspeckit` の版一覧は HTTP 404。名前の予約・所有は未確認。マージ後に main の手動 CI と Release の preview を実行する。Public 化、報告窓口の開設、署名と対応環境の判断、Environment と Trusted Publishing の設定、本番認証・タグ作成・外部公開は未実施。

## 2026-12-13 — M8 後の初公開準備

- [README](../README.md) の導入手順、[チュートリアル](tutorial.md)、[利用者向け Skill](../.agents/skills/use-infraspeckit/SKILL.md)、[貢献手順](../CONTRIBUTING.md) を整備。匿名サンプルで CLI 実行例15件を確認し、修正例の全9件合格と型違反をテストに追加した。2つの Skill で形式検査に成功。
- ローカル入出力、JSON の型名、カタログの機密フラグを共通化。診断、未登録パス、追加確認での子キー保護を強化した。Windows の Debug・Release ともビルド警告・エラー0、各280テスト成功。書式検査、NuGet 47件の台帳照合に成功。推移的依存を含む脆弱性照会で該当なし。パッケージ版の変更なし。
- 基点 `1012154` の取得時点で全参照から到達できた29コミットの履歴・マージ差分、コミットメッセージ、著者・コミッターのメールとパスを検査。Git fsck でエラーなし。Issue・PR の本文とコメント、PR 11件のレビュー、完了済み Actions 28回のログを含め、Gitleaks で検出なし。履歴は書き換えていない。
- [配布検査](distribution.md) に製品依存の版と告知の照合、単体版の同梱文書照合を追加。外部 Actions は公式リポジトリのコミットに固定。検査は対象時点の記録であり、公開前に対象コミットと成果物で再実施する。未取得の添付資料や個人情報の目視確認、非公開の報告窓口、配布先の所有権、署名と対応環境の確認は残る。Public 化や外部配布は未実施。

## 2026-12-13 — M8 設計差分・テスト報告書・エビデンス

- [#14](https://github.com/yomacky95/infra-spec-kit/issues/14) の [レビュー機能](review.md)を追加。`diff` で新旧設計を比較し、`test` では同じ判定から HTML 報告書と JSON エビデンスを生成する。[ADR 0012](adr/0012-review-evidence.md) を参照。
- Windows で Debug・Release とも警告・エラー0、各268テスト成功。書式と依存台帳47件の照合に成功。匿名の入力とモックで、設計差分、要件、未検証、取得失敗、エスケープ、機密情報の除外、再生成時のバイト一致を確認した。Chrome で PC 幅と幅390pxの表示を確認。
- M7 の実装後に既存の Storage Account 1件で実測の一致と意図的な不一致を確認した。M8 の検証では実環境への接続は行っていない。報告書は設定値と応答原本を含まない。次の候補は[初公開前の確認](roadmap.md#oss-公開の目標)。公開判断は別途行う。

## 2026-12-13 — M7 読み取り専用の ARM GET

- [#13](https://github.com/yomacky95/infra-spec-kit/issues/13) で [test --azure](azure-test.md) を追加。論理 ID、所属、完全な ARM ID、API 版を認証前に照合し、Azure CLI の認証と ARM GET を使う。応答は保存 JSON と同じ処理で比較し、取得失敗を ERROR として報告する。[ADR 0011](adr/0011-arm-get.md) を参照。
- Windows で Debug・Release とも警告・エラー0、各256テスト成功。書式と依存台帳47件を確認した。Azure.Identity 1.21.0 と推移依存を確認し、告知を更新。NuGet 脆弱性照会で該当なし。
- Storage Account、仮想ネットワーク、架空の型、複数サブスクリプションはモックで検証。Azure CLI は検証端末の PATH に見つからず、実ログインと実環境での疎通は未検証。次は [#14 報告書と差分](https://github.com/yomacky95/infra-spec-kit/issues/14)。公開判断は別途行う。

## 2026-12-13 — M6 保存 JSON とのオフライン比較

- [#12](https://github.com/yomacky95/infra-spec-kit/issues/12) で [test --snapshot](offline-test.md) を追加。宣言した項目の型・値と配列順、JSONPath による存在確認を判定し、テキストと JSON で PASS・FAIL・ERROR・SKIP を区別する。[ADR 0010](adr/0010-offline-test.md) を参照。
- Windows の Debug・Release で警告・エラー0、各220テストに成功。架空の型、Storage Account、複数の管理対象、破損入力と機密値の除外を検査した。書式、依存台帳31件が成功。JsonPath.Net 2.2.0（MIT）を追加し、他の解決版は変更なし。NuGet 脆弱性照会で該当なし。
- 実測取得とテスト報告書は未実装。次は [#13 読み取り専用 ARM GET](https://github.com/yomacky95/infra-spec-kit/issues/13)。公開判断は引き続き別途行う。

## 2026-12-13 — M5 HTML 設計書とテスト仕様書

- [#11](https://github.com/yomacky95/infra-spec-kit/issues/11) で [HTML の2形式](cli-reference.md#html-設計書とテスト仕様書)を追加。Excel と共通のマスク済み情報から、論理 ID・設定パス・要件対応表・追加確認・管理対象・変更履歴を出力する。[ADR 0009](adr/0009-html-reports.md) を参照。
- Windows で Debug・Release とも警告・エラー0、各166テスト成功。書式と依存台帳30件の検査に成功。カタログ有無、部分定義、再生成のバイト一致、HTML エスケープ、機密値除外、複数リソースの要件対応を検査した。Chrome で PC 幅とモバイル幅の表示を確認。配布候補の検査にも両形式を追加した。
- JSONPath の評価と合否判定は未実装。次は [#12 保存済み JSON との比較](https://github.com/yomacky95/infra-spec-kit/issues/12)。公開判断は M4 の未確認事項と合わせて別途行う。

## 2026-12-13 — M4 非公開の配布候補

- [#8](https://github.com/yomacky95/infra-spec-kit/issues/8)・[#9](https://github.com/yomacky95/infra-spec-kit/issues/9)・[#10](https://github.com/yomacky95/infra-spec-kit/issues/10) の[生成と検査](distribution.md)を追加。1つの CLI から .NET Tool、6 RID の単体版、マニフェスト、SHA-256 を生成する。公開操作は含めない。
- Windows x64 で SDK 10.0.401、ランタイム 10.0.12 を使用。隔離した dnx・グローバルインストール・単体版で JSON、終了コード 0/1/2、変更履歴付き Excel が一致。全6 RID の生成とランタイムの版・MIT 表示・告知を確認した。
- Debug と Release の各152テスト、書式検査、NuGet 台帳30件が成功。復元済みパッケージの脆弱性照会で該当なし。実行 OS ごとの結果は対象 PR の CI を参照。
- Windows・macOS は .NET 未導入端末での確認、配布用署名・公証が残る。Private の間は GitHub の非公開報告フォームの開設を確認できない。公開判断前に [SECURITY.md](../SECURITY.md) と監査範囲を再確認する。

## 2026-12-13 — 機能 MVP の受け入れ検査

- [#7](https://github.com/yomacky95/infra-spec-kit/issues/7) で空の作業フォルダーから実際の CLI を起動する11ケースを追加。カタログ有無、複数の管理対象、変更履歴、失敗時の診断と出力抑止を確認し、CI に README の実行例を追加した。
- Windows の Debug・Release ともビルド警告・エラー0、全152テスト、書式検査、NuGet 台帳30件の照合が成功。[検査範囲と配布前の未確認事項](mvp-acceptance.md)を記録した。
- 次は M4 の [#8 .NET Tool](https://github.com/yomacky95/infra-spec-kit/issues/8)。配布物の公開は別途判断する。

## 2026-12-13 — 設計書の変更履歴

- [#21](https://github.com/yomacky95/infra-spec-kit/issues/21) で設計 1.0・1.1 に任意の [changeHistory](specification-format.md#設計の変更履歴) を追加。履歴がある場合のみ Excel に専用シートを出力する。
- Windows Release で全141テストが成功。日付検査、履歴がない場合の互換性、改行と絵文字を含む長文の復元、マスキング、文字列セルを検査。Excel で[見本](../samples/change-history.yaml)の印刷と内部リンクの宛先を確認した。履歴は設計者が記述し、自動差分は対象外。

## 2026-12-13 — 複数の管理対象

- [#19](https://github.com/yomacky95/infra-spec-kit/issues/19) で[設計 1.1](specification-format.md)の管理対象・プロバイダー別の所属情報・参照検査を追加。1.0 は従来の構成を維持する。[ADR 0008](adr/0008-management-targets.md) に判断を記録した。
- Excel に管理対象一覧とリソース一覧を追加。管理対象名・所属情報とリンクを設定表にも表示し、対象の実 ID は明示指定時のみ出力する。クラウド接続は行わない。
- Windows の Debug・Release とも警告・エラー0、全129テスト、書式検査、NuGet 台帳30件の照合が成功。Excel で [Azure](../samples/targets.yaml) と[架空プロバイダー併用](../samples/mixed-targets.yaml)の2例を開き、リンク先と印刷を確認。長い表の改ページは閲覧環境に依存する。
- 次は [#7](https://github.com/yomacky95/infra-spec-kit/issues/7) で従来の2例に加えて両方の 1.1 サンプルを確認する。AWS や Google Cloud の正式対応、実測取得は未実装。

## 2026-12-13 — Excel の背景色と複数リソースの表示確認

- [#6](https://github.com/yomacky95/infra-spec-kit/issues/6) の出力で、塗りつぶしの色が指定されても適用フラグが無効になる問題を確認。Excel 出力時に Open XML の `applyFill` を有効にし、見出し・分類・設計値の色と適用指定を検査するテストを追加した。
- 同じプレビュー用ツールで修正前の白地と修正後の配色を確認。Windows 版 Excel でも3色と、4種類各1件・同じ型2件の[シート構成とリンク先](cli-reference.md#excel-出力)を確認した。利用者のアプリ内での表示は未確認。
- Windows の Debug・Release ともビルドは警告・エラー0、全108テストと書式検査が成功。次は [#7 機能 MVP 受け入れ検証](https://github.com/yomacky95/infra-spec-kit/issues/7)。

## 2026-12-13 — Excel パラメーターシートの再設計

- [#6](https://github.com/yomacky95/infra-spec-kit/issues/6) のレビューを受け、設計概要・種別ごとの設定表・API参照の構成に変更した。[ADR 0007](adr/0007-excel-rendering.md)に理由を記録。旧シート名・列位置に依存する参照は更新が必要。
- [表示定義](catalog-format.md#設定表の表示)から日本語の設定名、値、意味を引けるようにした。サンプルの7項目に表示を追加。型の検査範囲は従来の3項目を維持した。
- Excel で2例を読み戻し、初期表示と目次リンクを確認。Storage Account では印刷と背景色を除いたプレビューでも可読性を確認した。アプリ内プレビューごとの再現性は未確認。
- Windows の Debug と Release で警告・エラー0、両構成で全107テストが成功。書式検査と依存台帳30件の照合も成功した。NuGet の脆弱性照会で該当なし。
- 次は [#7 機能 MVP 受け入れ検証](https://github.com/yomacky95/infra-spec-kit/issues/7)。公開判断は引き続き [M4 の検証後](roadmap.md#oss-公開の目標)。

以下は各作業の完了時点の記録。現在の公開条件と次の作業は上記を参照。

## 2026-12-13 — 汎用 Excel 出力

- [#6](https://github.com/yomacky95/infra-spec-kit/issues/6) で [render](cli-reference.md#excel-出力) を追加。カタログなしでも表紙・一覧・種別ごとのシートを生成する。日本語名がない項目も API パスで追跡できる。
- [ADR 0007](adr/0007-excel-rendering.md) に従い、Core でマスクした設計情報を Excel 層に渡す。機密値の自動検出は完全ではない。独自の保護対象はカタログで指定し、入力に秘密の実値を含めない。
- ClosedXML 0.105.1 と推移的依存7件を追加し、フォントの告知も更新した。依存台帳30件の照合に成功。NuGet の脆弱性照会で該当なし。配布物の実ファイルと告知は M4 で再確認する。
- Windows で Debug・Release とも警告・エラー0、全102テストと書式検査が成功。README の2例を生成し、Excel で両サンプルのシートと主要セルを確認。Storage Account の印刷レイアウトも確認した。
- 次は [#7 クリーンな環境での機能 MVP 受け入れ検証](https://github.com/yomacky95/infra-spec-kit/issues/7)。公開判断は [M4 の検証後](roadmap.md#oss-公開の目標)。

## 2026-12-13 — 設計値と組織ポリシーの検証

- [#5](https://github.com/yomacky95/infra-spec-kit/issues/5) でリソースの論理 ID 重複を検出し、カタログ指定時に型・許容値・必須パス・禁止値を検査するようにした。部分検証では未登録パスを表示し、`--strict` ではエラーにする。検査範囲は指定したカタログに限られる。
- [CLI](cli-reference.md) と[診断コード](validation-rules.md)を更新。入れ子・配列・値の区別・版違い・機密値の非表示をオフラインで確認した。Windows でのチェックアウト時も C# の改行が既存の LF 規約に従うようにした。
- Windows の Debug・Release ビルドは警告・エラー0、両構成とも全92テストが成功。依存台帳22件の照合、書式検査、正常例・異常例の終了コード確認も成功した。
- 次は M3 の [#6 汎用 Excel 出力](https://github.com/yomacky95/infra-spec-kit/issues/6)。公開判断は [M4 の検証後](roadmap.md#oss-公開の目標)。

## 2026-12-12 — 外部 YAML カタログの読み込み

- [#4](https://github.com/yomacky95/infra-spec-kit/issues/4) で [カタログ形式 1.0](catalog-format.md) と専用スキーマを追加。`validate` でローカルファイルまたはディレクトリと、任意のカタログ版を指定できる。未指定時の JSON は維持した。
- 架空の型と Storage Account の部分定義を同じ処理で照合し、未登録パスと API 版の不一致を報告する。定義の破損、重複、版の競合はエラーとする。Azure 接続は不要。
- Windows で依存台帳22件の照合、Release ビルド（警告・エラー0）、全66件のテスト、書式検査、カタログ有無のサンプル実行が成功した。
- 次は [#5](https://github.com/yomacky95/infra-spec-kit/issues/5)。設計値の型・許容値、組織ルール、論理 ID の重複、厳密検証は未実装。公開判断は引き続き [M4 の検証後](roadmap.md#oss-公開の目標)。

## 2026-12-12 — 汎用エンジンと配布方針

- [ADR 0004](adr/0004-resource-agnostic-engine.md)、[0005](adr/0005-external-catalogs.md)、[0006](adr/0006-cli-distribution.md) を採用し、開発規約に反映。Storage Account を共通処理のサンプルと位置付けた。今回は設計と計画のみを変更し、CLI の仕様と実装は維持した。
- [ロードマップ](roadmap.md)を GitHub の8 Milestone・14 Issue に対応付けた。M1 と #1〜#3 は完了。次は [#4 外部カタログの読み込み](https://github.com/yomacky95/infra-spec-kit/issues/4)。外部定義の正式なスキーマ、追加検証、Excel、汎用比較は未実装。
- M3 で機能 MVP、M4 で配布の検証を完了してから初公開を判断する。現時点では非公開。ローカルフィードでの dnx 実行と win-x64 単体 EXE は試作で確認済み。別の .NET 未導入環境、他の OS・CPU、正式配布手順は未検証。
- Windows で依存台帳22件の照合、Release ビルド（警告・エラー0）、全37件のテスト、書式検査、正常サンプルの JSON 検証が成功した。

## 2026-12-12 — GitHub での非公開開発開始

- Private リポジトリを作成し、既定ブランチを main とした。Issues と GitHub Actions が有効であることを確認した。
- 47ファイルを初回コミット `3602889` として push した。Gitleaks でステージ内容と初回コミットを検査し、秘密情報の検出はなかった。
- Windows と [GitHub Actions の Ubuntu 環境](https://github.com/yomacky95/infra-spec-kit/actions/runs/48984903158)で、依存台帳22件の照合、Release ビルド、全37件のテスト、書式検査、サンプル YAML 検証が成功した。
- Dependabot のアラートとセキュリティ更新を有効化。通常のバージョン更新は NuGet と GitHub Actions を週次で確認する設定とした。
- 当初は機能 MVP 完成時に公開可否を判断する計画とした。現在は[配布検証後の公開判断](roadmap.md#oss-公開の目標)に更新した。

## 2026-12-12 — 依存ライブラリと第三者告知の管理

- [依存台帳](dependencies.md)と[第三者告知](../THIRD-PARTY-NOTICES.md)を追加。NuGet の解決結果は製品6件、テスト専用16件。ライセンス条文は MIT と Apache-2.0 を収録し、個別の帰属と追加告知を併記した。
- [更新スキル](../.agents/skills/update-nuget-notices/SKILL.md)、開発規約、PR 項目を追加。CI は復元後に両文書の表と告知節を検査する。著作権表示の変更や個別の利用条件は手動レビューの対象。
- スキルの形式検証と全22件の照合が成功。隔離したデータで追加・削除・版違い・ライセンス変更・告知欠落・再生成の動作を確認した。Windows 上で Release ビルド、テスト37件、書式検査、サンプル検証が成功。NuGet 監査で既知の脆弱性の報告なし。
- GitHub 上の CI は未実行。配布時は実際の同梱物を再確認する。次の開発作業は [I04](roadmap.md)。

## 2026-12-12 — 初回コミット前の公開準備

- [MIT ライセンス](../LICENSE)を採用し、[ADR 0003](adr/0003-license.md) に選定理由を記録した。復元済み NuGet パッケージは重複を除き22件。MIT が14件、Apache-2.0 が8件。バイナリ配布時の第三者表示は配布内容の確定後に整備する。
- 初回コミット候補を Gitleaks 8.30.1 と個人情報・環境固有情報のパターン検索で確認した。実際の認証情報、個人メール、Azure の実 ID は検出されなかった。検査対象は作業ツリーの Git 追加候補で、無視ファイルは含まない。今後の変更はコミット前に再確認する。
- ローカル設定、証明書、Terraform の状態・変数ファイルの除外を拡張。Release ビルドは警告・エラー 0、テストは全37件成功。書式検査に合格し、NuGet 監査で既知の脆弱性の報告なし。
- 初回コミット、リモート作成、公開は未実施。公開前に著作権表示と脆弱性の非公開報告窓口を確認する。次の開発作業は [I04](roadmap.md)。

## 2026-12-12 — 0.1.0 開発版

作業開始時は AGENTS.md のみ。[M1 の I01〜I03](roadmap.md) をローカルで実装。CLI、Core、xUnit の3プロジェクト、YAML 読み込み、JSON Schema 構造検証、テキストと JSON 診断、正常・異常サンプルを用意した。CI、Dependabot、Issue と PR のテンプレートも作成済み。

### 確認結果

Windows x64、SDK 10.0.401、ランタイム 10.0.12。Azure 接続なし。

| 確認 | 結果 |
| --- | --- |
| dotnet restore / build / test | Debug と Release でビルド警告・エラー 0、各 37 件成功、失敗・スキップ 0 |
| dotnet format --verify-no-changes --no-restore | 成功 |
| README の正常例・異常例 | text と JSON で正常終了 0、数値 version は ISK203、終了 1 |
| CLI テスト | 読み取り失敗・引数違反は終了 2。JSON を診断スキーマと照合 |
| dotnet package list --vulnerable --include-transitive --no-restore | 使用したソースで既知の脆弱性の報告なし |

初回テストで入れ子の assertions の必須項目診断に失敗した。入力の JSON Pointer を基に properties、items とローカル参照をたどるよう修正し、回帰ケースを追加した。スキーマに複数の分岐を導入する場合はこの解決方法を見直す。

### 未完了と次の作業

- 次は **I04**。Storage Account の公式 GET 仕様を確認し、カタログ定義とテストを作る。現時点では expected 内の Azure 固有の名前・型・許容値や API バージョンの実在性を保証しない。
- I05〜I07 の型別検証、Excel 生成・セル検査、MVP 受け入れ確認は未着手。JSONPath 評価、Azure 取得・比較も未実装。入力範囲は[仕様](specification-format.md)を参照。
- ローカル Git を main で初期化し、このリポジトリだけに GitHub の noreply アドレスを設定。作成者とコミット実行者の両方に反映されたことを確認した。初回コミットとリモート設定は未実施。
- GitHub CLI 2.103.0 は認証済み。所有者・承認確定後に GitHub リポジトリ作成、Issue 登録、実環境の CI 確認を行う。CI の各 .NET コマンドは Windows で実行し、Ubuntu のホストランナーでは未確認。
