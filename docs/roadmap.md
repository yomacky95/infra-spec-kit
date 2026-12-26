# ロードマップ

[1.9.0](../CHANGELOG.md#190) は 2026-12-26 に公開済み。[インストール](../README.md#インストール)と[チュートリアル](tutorial.md)から試せる。受け入れ条件と進捗は [GitHub Issues](https://github.com/yomacky95/infra-spec-kit/issues) で管理する。

<a id="190-以降の候補"></a>

<a id="190-の計画"></a>

## 1.9.0 の実績

**設計を変更した人とレビューする人が、どこが変わったか、どの設定を再確認するか、表示名をどこに補うかを同じ帳票で確認できる。** [計画 #191](https://github.com/yomacky95/infra-spec-kit/issues/191) と [1.8.0 での実測](development-status.md#inventory-180)を基準に、設計の比較から PR 用の要約までをまとめて[公開した](development-status.md#release-190)。

例えば、既存の設計に再試行回数を追加すると、未編集のカタログでは既存の表示名2件も候補に挙がる。1.9.0 では設計差分1件から新しい設定行に移動し、今回追加する表示名1件を確認できる。編集後に再生成すると、設計差分は1件のまま、その変更に関する表示名の不足だけが0件になる。

### 一連の作業と完了条件

| 利用者の操作 | 確認できること | 受け入れ例 |
| --- | --- | --- |
| 旧版と新版の設計 YAML を指定する | 追加・削除・値変更・型変更と、管理対象・要件・照合規則の変更 | Storage を含む例は従来の `diff` と同じ8件。親の削除は子の数によらず1件 |
| Excel の変更一覧から該当箇所へ移動する | 新版の設定表と一覧を往復でき、旧版にしかない項目は一覧で区別できる | 同じ型が複数あっても対象を取り違えない。印刷時も色に頼らず区分が分かる |
| HTML の設計書とテスト仕様書を開く | 変更した設定、関連要件、再確認する項目をたどれる | 配列の移動後に容量変更1件を確認。追加確認や対象の変更も示し、テストは未実行と明記する |
| 表示カタログの編集先を確認する | 新版全体の不足と、今回の変更に関係する不足が分かる | 全体で ADD 1・UPDATE 2 のうち、今回の対象は ADD 1。未指定、版不一致、不足0件を区別する |
| PR に載せる情報を選ぶ | 設計差分の件数と確認事項を Markdown に保存できる | 設定値、ID、パス、自由記述を転記しない。テスト結果の要約とは分け、外部には投稿しない |

### 比較と互換性の方針

- [CLI](cli-reference.md#design-review) は `render <新版> --baseline <旧版>` と `diff <旧版> <新版> --markdown <新規ファイル.md>`。[演習](review.md#design-review)で試せる。[従来の手順](review.md#変更した設計をレビューする)は引き続き使える。帳票作成時にテストやクラウドへの接続は行わない。
- [既存の比較規則](adr/0012-review-evidence.md)で一度判定し、出力側で値や表示名を比較し直さない。変更件数、影響する設定行の数、[表示カタログ](adr/0018-catalog-coverage.md)の編集候補数を分ける。手書きの `changeHistory`、文書のメタデータ、未参照の管理対象は差分に数えない。
- 旧版の削除と新版の追加は同じパスでも別の変更。削除は旧版側に残し、実環境の削除とは扱わない。移動先が一意に決まるときだけリンクを作る。旧値、配列のキー値、保護対象の子は比較欄に出さない。
- カタログなしでも比較できる。新版の表示名は対応する型・API 版・選択版に限り使用する。無効な定義や厳密検証の失敗を無視しない。表記の編集と検査の合否は別に扱う。
- 指定なしの CLI、証跡 JSON、終了コード、帳票の内容を維持する。新しい設計形式、リソース固有の実装、自動編集、実測は今回の範囲外。

### [v1.9.0 の作業](https://github.com/yomacky95/infra-spec-kit/milestone/23)

- [#192 設計差分の前後の位置と変更件数を帳票間で共有する](https://github.com/yomacky95/infra-spec-kit/issues/192)
- [#193 旧設計を指定して新版の設計書とテスト仕様書を生成できるようにする](https://github.com/yomacky95/infra-spec-kit/issues/193)
- [#194 変更した設定と表示カタログの編集候補を対応付ける](https://github.com/yomacky95/infra-spec-kit/issues/194)
- [#195 Excel で設計変更の一覧と設定表を往復できるようにする](https://github.com/yomacky95/infra-spec-kit/issues/195)
- [#196 HTML の設計書とテスト仕様書で変更箇所と確認対象をたどれるようにする](https://github.com/yomacky95/infra-spec-kit/issues/196)
- [#197 設計差分から PR 用の Markdown 要約を出力する](https://github.com/yomacky95/infra-spec-kit/issues/197)
- [#198 設計変更レビューの一連の操作と 1.8.0 互換性を両配布形式で検証する](https://github.com/yomacky95/infra-spec-kit/issues/198)

Excel と HTML は同じ判定と編集候補を使い、Markdown は同じ判定を集計する。[両配布形式の検査結果](development-status.md#design-review-190)を参照。[公開準備 #201](https://github.com/yomacky95/infra-spec-kit/issues/201) と[公開物の検証 #203](https://github.com/yomacky95/infra-spec-kit/issues/203) で両配布形式を照合した。

<a id="160-の次に検討すること"></a>
<a id="180-以降の候補"></a>

## 1.10.0 以降の候補

以下は仮の順序。各版で実際の利用例を確かめ、次のまとまりに進むかを判断する。

| 候補 | まとめて提供する機能 | 着手・完了の判断材料 |
| --- | --- | --- |
| 1.10.0　複数環境の一括検査 | 設計と保存 JSON の組を明示した一覧、全件の事前検査、個別実行、結果一覧、失敗分の再実行 | 開発・検証・本番の例で、入力不備と設定不一致を区別し、正常な環境の証跡を上書きせずに再確認できる。時系列を比較する `compare-history` と区別する |
| 1.11.0　変更後の再テストと引き継ぎ | 設計変更とテスト結果の対応、未実行・除外・比較不能の確認先、再実行後のレビュー用要約 | 1.9.0 の変更一覧と検査結果を手で突き合わせる例を集める。設計の変更だけで合格した項目を解消に数えず、対象と実行順を特定できない場合は対応を推測しない |
| 需要に応じて別途判断 | クラウドからの読み取り範囲の拡張、Windows・macOS の正式対応 | 新しい型はまず [YAML と保存 JSON](adr/0004-resource-agnostic-engine.md)で検証する。実測には読み取り権限・機密保護・模擬試験、正式配布には[環境別の確認](distribution.md#対応環境と制限)が必要 |

Web UI・MCP は時期未定。クラウドへの書き込み、秘密の取得、PR の自動承認は対象外。

### 今後の変更方針

- マイナー版では、利用者が一連の作業を完了できるように関連機能をまとめる。実装はレビューしやすい Issue と PR に分け、個々のマージのたびに版を上げない。
- Milestone に利用例と完了条件を置く。公開判断の前に、両配布形式で一連の操作を試し、旧版から改善した点を示す。機能数の下限は設けず、単独でも一連の作業を完結できる大きな機能は独立した版にできる。
- 文書や表示の軽微な改善は随時マージし、原則として次の配布に含める。判定の誤りや機密値の露出は機能追加より優先し、互換性を維持できる修正は必要に応じてパッチ版で先に届ける。

[CLI の互換性](compatibility.md#変更時の判断)を守り、追加情報は明示的に選べるようにする。既存スキーマで拒否されるフィールドを既定出力に追加しない。破壊的変更は次のメジャー版で移行手順とともに扱う。候補ごとに [M15 の公開条件](#m15--100-の公開条件)と[リリース手順](tag-release.md)に沿って判断する。

<a id="180-の計画"></a>

## 1.8.0 の実績

**前回の不一致が直ったかを確かめ、途中の変化を追い、確認が必要な点を PR に残せるようになった。** [4回分の演習](tutorial.md#history)で一連の操作を試せる。

[当初の計画 #176](https://github.com/yomacky95/infra-spec-kit/issues/176) · [範囲の見直し #181](https://github.com/yomacky95/infra-spec-kit/issues/181) · [Milestone](https://github.com/yomacky95/infra-spec-kit/milestone/22) · [公開版の検証結果](development-status.md#release-180)

### 利用者が確認できること

| 確認したいこと | 1.8.0 の機能 | 受け入れ例 |
| --- | --- | --- |
| どこから調べればよいか | 比較 HTML で比較不能の行数と論理 ID 数を分け、前後の状態と理由に移動する | 同じ3行でも、1対象の除外と3対象の設計変更を区別できる |
| 並べ替え後に同じ要素が直ったか | 両回の設計と保存 JSON を明示し、キー付き配列の照合を選べる | 前回の添字0から今回の添字1に移動した要素の解消と、別の要素の新規不一致を区別できる |
| 途中で直った問題が再発していないか | 3回以上の設計と証跡を指定順に読み、隣接する区間を HTML と JSON で比較する | FAIL → PASS → FAIL → SKIP を「解消」「新規不一致」「比較不能」の3区間で追える |
| PR でどこまで共有するか | 2回比較または履歴から、件数と確認事項をまとめた Markdown をローカルに出力する | 設定値、論理 ID、配列キー値やファイル名を転記せず、共有前に内容を確認できる |

### 完了した作業と検証条件

1. [#177 集計規則](https://github.com/yomacky95/infra-spec-kit/issues/177) → [#178 比較 HTML](https://github.com/yomacky95/infra-spec-kit/issues/178)。比較不能の行に現れる表示可能な ID だけを重複なく数える。実行全体と ID を識別できない行はそれぞれ別に示す。実リソース数や未検証数と取り違えない。[1.7.0 の検証例](development-status.md#同じ比較不能3行でも確認先は異なる)を使う。
2. [#182 キー付き配列](https://github.com/yomacky95/infra-spec-kit/issues/182)。前後の対応が確定し、同じ定義で検査した要素だけを比較する。キー値は出力しない。キーのない配列や対応が曖昧な行は比較不能のままにする。入力エラーは既存の規則に従って扱う。
3. [#183 実行履歴](https://github.com/yomacky95/infra-spec-kit/issues/183)。保存 JSON 由来の証跡を対象とする。各区間の判定は同じ2回分を単独で比較した結果と一致させる。ファイル名から順序を推測せず、除外やエラーの期間を飛び越えて解消や再発を判断しない。
4. [#184 PR 用 Markdown](https://github.com/yomacky95/infra-spec-kit/issues/184)。確定した判定を再利用し、HTML・JSON と同じ件数を示す。外部への投稿や PR の承認は行わない。
5. [#179 両配布形式での検証と手順](https://github.com/yomacky95/infra-spec-kit/issues/179)。Tool と単体版で、配列の並べ替えから解消、新規不一致、除外までを含む履歴を作り、HTML で確認した内容を要約と照合する。1.7.0 の証跡、機密保護、エラー時の出力、印刷と狭い画面の検査も行う。

既存コマンドの既定の判定、証跡、通常テキスト、JSON、終了コードを維持する。[比較 JSON](../schemas/result-comparison.schema.json) の `summary.incomparable` は引き続き行数。新しい比較規則と出力は明示的に選択し、必要なスキーマを別途定義する。再現検査で中止した場合は比較結果も要約も作らない。[CLI と入出力形式](cli-reference.md#history)と[4回分の演習](tutorial.md#history)を参照。

<a id="170-の計画"></a>

## 1.7.0 の実績

**前回と今回の判定を保存 JSON から再現し、証跡と食い違ったら比較を止められる。** [公開版の検証結果](development-status.md#170-の公開と判定の再現検査) · [計画 #166](https://github.com/yomacky95/infra-spec-kit/issues/166) · [Milestone](https://github.com/yomacky95/infra-spec-kit/milestone/21) · [1.6.0 の実装と再現結果](development-status.md#160-公開後の実装棚卸し)

例えば、容量の期待値が 0、保存データが 10 で前回は不一致だったとする。今回、期待値だけを 10 に変えればテストは合格する。通常の比較では、旧設計を省くと前回にも今回の設計を使うため「解消」と表示される。両方の設計を渡すと、検査の定義が変わったため「比較不能」になる。

### どう使い分けるか

- **通常の比較を使う場合**　当時の設計と証跡を[判断表](review.md#pr-review)に沿って照合する。保存 JSON は不要。設計が違うときは必ず旧設計も指定する。
- **判定の再現を求める場合**　両回の保存 JSON が手元にあるときだけ選ぶ。前後それぞれに設計を明示し、各回のテストをオフラインで再実行する。上の例で前回にも新設計を渡すと、再実行は PASS、前回の証跡は FAIL になる。この食い違いを検出した時点で比較を止める。
- **対応が分からない場合**　判定が一致しても、異なる入力から同じ結果を得られる。取得元や時系列が不明なら判断を保留する。検査のために保存データの保管を義務付けたり、Azure に再接続したりしない。

<a id="実装順と完了条件"></a>

### 1.7.0 の実装順と完了条件

| 順序 | 作業 | 完了の目安 |
| --- | --- | --- |
| 1 | [#167 判定の照合規則と Core](https://github.com/yomacky95/infra-spec-kit/issues/167) | 失敗件数が同じでも検査や理由の違いを検出する。並び順は問わず、重複した判定は出現回数も照合する |
| 2 | [#168 比較前の任意検査](https://github.com/yomacky95/infra-spec-kit/issues/168) | 片側の指定、旧設計の省略、再現できない判定は終了 2。比較結果を出さずに確認すべき側を示す |
| 3 | [#169 両配布形式の検証と手順](https://github.com/yomacky95/infra-spec-kit/issues/169) | 公開済みの証跡を読める。両形式で解消、設計変更、除外、検査中止を再現し、判断の限界を示す |

検査を選んだ場合だけ両方の設計と保存 JSON を必須にする。[追加した引数](cli-reference.md#保存-json-から判定を再現する)は `--before-snapshot` と `--after-snapshot`。再現した FAIL は比較でき、SKIP は未検証のまま扱う。ERROR を含む場合はこの検査では中止する。検査を選ばない場合の [終了コードと出力](review.md#コマンドごとに終了コードを読む)は変わらない。証跡や比較 JSON に入力値、実 ID、ハッシュは追加していない。

<a id="160-の計画"></a>

## 1.6.0 の実績

[計画 #156](https://github.com/yomacky95/infra-spec-kit/issues/156) · [1.5.0 公開後の棚卸しと検証結果](development-status.md#150-公開後の実装棚卸し) · [1.6.0 の Milestone](https://github.com/yomacky95/infra-spec-kit/milestone/20)

**PR で「何を変更したか」「今回どこが失敗したか」「前回と比べて何が変わったか」を分けて読める。** 例えば容量の期待値を変えると、実測値が同じでもテストが合格に変わる。旧設計を渡し忘れると、その変更を不一致の解消と取り違えることがある。各実行の設計と証跡を対で管理するところから始める。

### 1.6.0 の実装順と完了条件

| 順序 | 作業 | レビューで確認できること |
| --- | --- | --- |
| 1 | [#157 設計と証跡を対応付ける演習](https://github.com/yomacky95/infra-spec-kit/issues/157) | 今回の判定が同じ PASS でも、保存データの修正は解消、期待値の変更は比較不能と区別できる |
| 2 | [#158 判断表と PR 記入例](https://github.com/yomacky95/infra-spec-kit/issues/158) | 前後とも FAIL 2件の例から新規と継続を拾い、除外やエラーで判断を保留した理由と次の確認事項を記載できる |
| 3 | [#159 両配布形式での検証と案内](https://github.com/yomacky95/infra-spec-kit/issues/159) | 匿名の Storage と架空型で9通りを再現し、Tool と単体版で終了コードと比較 JSON が一致する。不正な入力で比較結果がない場合も区別できる |

[設計差分とテスト報告書](review.md)にある既存の操作を使う。`diff` は設計変更、`preflight` は入力の準備状況、`test` は各回の判定、`compare-results` は判定の変化を扱う。設計と証跡の対応を確認できないときは解消の判断を保留する。公開する例は匿名データに限り、実データや対応表、生の証跡は PR や公開ログに載せない。

[演習](tutorial.md#テストが合格に変わった理由を調べる)と[レビューの判断表](review.md#pr-review)を整備し、[公開版 1.6.0 の両形式で検証した](development-status.md#160-の公開とレビュー手順の検証)。CLI、JSON スキーマ、比較規則は変更していない。マージ可否の一律判定、GitHub への自動投稿、クラウド接続の追加は対象外。

<a id="150-以降の計画"></a>
<a id="150-の実績と今後の計画"></a>

## 1.5.0 の実績

[計画 #146](https://github.com/yomacky95/infra-spec-kit/issues/146) · [1.4.0 公開後の棚卸し](development-status.md#140-公開後の実装棚卸し) · [1.5.0 の Milestone](https://github.com/yomacky95/infra-spec-kit/milestone/19)

**1.5.0 では、表示カタログの編集案を JSON で取得し、人の確認が必要な項目を区別できる。** エージェント向け手順の版番号の誤記も修正した。[公開版の検証結果](development-status.md#150-の公開と編集案の検証)と[演習](tutorial.md#json-で編集案を読み分ける)を参照。

### 1.5.0 の実装順と完了条件

| 順序 | 作業 | 完了を判断する例 |
| --- | --- | --- |
| 1 | [#147 導入例の版番号と回帰テスト](https://github.com/yomacky95/infra-spec-kit/issues/147) | 1.3.0 の手順を 1.4.0 用に展開しても、機能の初出と制約は 1.3.0 のまま。導入例の説明・NuGet リンク・dnx 指定だけが 1.4.0 になる |
| 2 | [#148 カタログ編集案の JSON と専用スキーマ](https://github.com/yomacky95/infra-spec-kit/issues/148) | 追加・修正・要確認をテキスト解析なしで区別できる。型未登録や API 版違いでは編集を提案しない |
| 3 | [#149 両配布形式での検証と演習](https://github.com/yomacky95/infra-spec-kit/issues/149) | 上の2件を反映した .NET Tool と単体版で、Storage と架空型の完了・不足・入力エラー、編集後の再確認を再現できる |

回帰テストでは導入例と実行版を意図的に変え、本文中の同じ版番号が保持されることを確認する。3種類の導入先で同梱資料のリンクと上書き拒否を維持する。

### 編集案をどう使い分けるか

[公開版での検証](development-status.md#同じ不足パスでも必要な作業は変わる)では、日本語名がない3件のうち、どれを人が確認すべきかは不足パスだけでは決められなかった。

| 目的 | 使う機能 | 次の操作 |
| --- | --- | --- |
| 不足の有無とパスを知る | 公開済みの `catalog coverage --format json` | 充足していれば点検を終える |
| 担当者が編集箇所を読む | 公開済みの `catalog plan` | 追加なら新規に記入し、修正なら既存の定義を見直す。要確認は個別に確認する |
| CI や AI が編集種別で処理を分ける | 公開済みの `catalog plan --format json` | 要確認を人に戻す。照合できない場合は型と版を確認する |

既存の[編集判定](../src/InfraSpecKit.Core/CatalogCoverage.cs)を共用し、既定のテキストと [coverage JSON](../schemas/catalog-coverage.schema.json) を維持する。終了コードは完了 0、不足・未一致 1、エラー 2。設定値、リソース名、表示名、保護対象の子パスは出さない。表示名の推測や YAML の自動書き換えは行わず、手動で編集した後に再点検する。表示名を補っても [API 制約の検証範囲](adr/0018-catalog-coverage.md)は変わらない。

<a id="140-以降の計画"></a>

## 1.4.0 の実績

[計画 #136](https://github.com/yomacky95/infra-spec-kit/issues/136) · [1.3.0 公開後の棚卸し](development-status.md#130-公開後の実装棚卸し) · [公開版の検証結果](development-status.md#140-の公開と比較レポートの検証)

### 1.4.0 で比較レポートに設定項目名を併記する

[販売管理の演習](tutorial.md#不一致の件数が同じときに内訳を比べる)では、不一致は前回も今回も2件。[項目名を表示する演習](review.md#比較-html-に項目名を添える)で今回の設計に対応する表示カタログを指定すると、次のように読める。

| 区分 | 比較 HTML の表示例 | 確認できること |
| --- | --- | --- |
| 新規 | HTTPS の必須化 · `/properties/supportsHttpsTrafficOnly` | 前回 PASS → 今回 FAIL |
| 継続 | Blob の匿名アクセス · `/properties/allowBlobPublicAccess` | 前回 FAIL → 今回 FAIL |
| 解消 | 追加確認 `TAG-001` · `$.tags.Owner` | 前回 FAIL → 今回 PASS。追加確認 ID をそのまま追える |
| 継続合格 | 配置リージョン · `/location` など5件 | 前回 PASS → 今回 PASS |
| 比較不能 | `network-monitor` · エラーまたは除外 | 両方 SKIP。解消に含めない |

[1.4.0 の Milestone](https://github.com/yomacky95/infra-spec-kit/milestone/18) · [公開前検査 #142](https://github.com/yomacky95/infra-spec-kit/issues/142)

1. [#137 表示名の決定](https://github.com/yomacky95/infra-spec-kit/issues/137) — [単回報告書の規則](adr/0012-review-evidence.md)を再利用する。比較可能な設定の論理 ID とパスが、今回の設計とカタログに一意に対応する場合だけ日本語名を使う。追加確認、片側だけの記録、保護された項目や曖昧な対応には名前を推測しない。
2. [#138 CLI と HTML](https://github.com/yomacky95/infra-spec-kit/issues/138) — #137 を使い、`compare-results --report` で任意の `--catalog` と `--catalog-version` を受け取る。項目名のない行には従来の保護済みパスを残す。壊れた定義、競合、指定した版の選択失敗では終了 2 とし、報告書を作らない。
3. [#139 配布検証と演習](https://github.com/yomacky95/infra-spec-kit/issues/139) — .NET Tool と単体版で上表の集計と、架空型の「容量」と未登録パスが同居する例を検証した。1.3.0 の証跡もそのまま読める。

有効な表示指定が変えるのは比較 HTML だけ。名前や値の別名で検査を結び付けず、[同一性の判定](adr/0020-result-comparison.md)、テキスト、JSON、終了コード、既存の証跡を維持する。カタログなしでも動作し、比較時にクラウドへ接続しない。過去の表示名の復元、配列の再対応、API 制約や組織ルールによる再判定は対象外。

<a id="110-以降の計画"></a>

## 1.1.0〜1.3.0 の実績

[計画 #104](https://github.com/yomacky95/infra-spec-kit/issues/104) で検討した3つの課題を 1.1.0〜1.3.0 で公開した。

| 公開版 | できること | 確認方法 |
| --- | --- | --- |
| [1.1.0](https://github.com/yomacky95/infra-spec-kit/milestone/15) | 設計変更後に、表示カタログのどこを追加・修正すればよいか分かる | 公開済み。[編集前後を確認する演習](tutorial.md#発展編-既存のカタログを手直しする)と[公開物の検証](https://github.com/yomacky95/infra-spec-kit/issues/116) |
| [1.2.0](https://github.com/yomacky95/infra-spec-kit/milestone/16) | Excel の設定表を途中のページから読んでも対象を特定できる | 公開済み。[印刷手順](tutorial.md#2-設計レビュー用の資料を作る)と[公開物の検証](https://github.com/yomacky95/infra-spec-kit/issues/124) |
| [1.3.0](https://github.com/yomacky95/infra-spec-kit/milestone/17) | 前回から新たに失敗した検査と、解消・継続した検査を見分けられる | 公開済み。[不一致の内訳を比べる演習](tutorial.md#不一致の件数が同じときに内訳を比べる)と[公開物の検証](https://github.com/yomacky95/infra-spec-kit/issues/134) |

### 1.1.0 の実績

[`catalog coverage`](cli-reference.md#表示名の不足を確認する) は英語名しかない項目も未登録の項目も「不足」として数える。[`catalog scaffold`](cli-reference.md#表示カタログのひな形を生成する) は新規作成用で、名前を付けた項目も含めて全体のひな形を作る。1.1.0 で追加した [`catalog plan`](cli-reference.md#表示カタログの編集箇所を確認する) は既存の定義を読み、**編集が必要な箇所だけを一覧で示す**。ファイルへの反映は担当者が行う。

| 順序 | Issue | 完了を判断する例 |
| --- | --- | --- |
| 1a | [#105 公開版との互換性](https://github.com/yomacky95/infra-spec-kit/issues/105) | .NET Tool と単体版の両方で 1.0.0 と候補版の既存操作を比較し、判定・終了コード・JSON の差を検出できる |
| 1b | [#106 編集箇所の分類](https://github.com/yomacky95/infra-spec-kit/issues/106) | 未登録は追加、英語名のみ・未編集の仮名は修正と分かる。複数リソースで同じパスを重複させず、保護された項目や API 版違いを誤って補完しない |
| 2 | [#107 CLI で一覧表示](https://github.com/yomacky95/infra-spec-kit/issues/107) | #106 の結果をオフラインで確認でき、入力や既存の JSON 出力を変更しない。値や機密項目の子パスを表示しない |
| 3 | [#108 手順と配布版の検証](https://github.com/yomacky95/infra-spec-kit/issues/108) | #105 と #107 を合わせ、架空型と Storage で表示名、帳票、判定を確認する。サンプルと同梱 Skill から再現できる |

例えば [widgets](../samples/widgets.yaml) に `retryCount` を追加すると、[既存のカタログ](../samples/catalogs/widgets.catalog.yaml)にある「容量」はそのまま使える。`featureEnabled` と `retryCount` だけが案内され、担当者が日本語名を補った後は再実行しても編集対象がないことを確認する。API 未登録は引き続き2件。翻訳の自動生成、別の版からの転記、他の設計で使う定義の削除は行わない。

### 1.2.0 の Excel パラメーターシート

- [#118 設定表](https://github.com/yomacky95/infra-spec-kit/issues/118) — 同一種別を1枚にまとめたまま、印刷した各ページで名前・論理 ID・管理対象と設定値を照合できる。
- [#119 長文と見出し](https://github.com/yomacky95/infra-spec-kit/issues/119) — 設計理由や履歴の続きがどの項目・改訂に属するか、塗りつぶしがなくても分かる。
- [#120 回帰検証](https://github.com/yomacky95/infra-spec-kit/issues/120) — 実際の Excel で印刷を確認し、CI では Excel を使わずに印刷範囲・見出し・リンクと出力内容を検査する。

### 1.3.0 のテスト実行結果の比較

- [#126 照合](https://github.com/yomacky95/infra-spec-kit/issues/126) — 既存の証跡と設計を検証し、[同じ検査と確認できた範囲](adr/0020-result-comparison.md)で判定を追う。
- [#127 CLI](https://github.com/yomacky95/infra-spec-kit/issues/127) — `compare-results` で変化と比較不能の理由をテキスト・JSON・HTML で読む。
- [#128 配布検証](https://github.com/yomacky95/infra-spec-kit/issues/128) — 架空型と Storage を検証し、Tool と単体版で同じ演習結果が得られることを確かめる。

## 1.0 のゴール

**チームが設計 YAML を Git で管理し、CLI を更新しても同じ設計と取得データから同じ判定を得られること。** 設計者は Excel や HTML で設定の意図を読み、運用担当者は変更点から未検証・不一致の理由をたどり、CI は終了コードと JSON で判断できるようにする。

[計画 #56](https://github.com/yomacky95/infra-spec-kit/issues/56) に沿って実行前の点検と実行後のレビューを改善し、[互換性と配布の受け入れ条件](requirements.md#10-の受け入れ条件)を定めた。CLI の 1.0 と、既に利用できる設計 YAML・カタログの形式 1.0 / 1.1 は独立して扱う。

[v1.0.0](https://github.com/yomacky95/infra-spec-kit/milestone/14) を .NET Tool と単体版で公開した。今後の変更では[互換性の範囲](requirements.md#互換性の範囲)を守り、[対応環境](distribution.md#対応環境と制限)ごとに動作を検査する。

### M15 — 1.0.0 の公開条件

[棚卸し結果](development-status.md#2026-12-20--100-の公開条件の棚卸し)と [CLI 1.0 の互換性](compatibility.md)を基に、候補版を検証した。公開判断は [#92](https://github.com/yomacky95/infra-spec-kit/issues/92)、公開後の実物検査は [#93](https://github.com/yomacky95/infra-spec-kit/issues/93) に記録した。

| 順序 | 確認すること | 完了の目安 |
| --- | --- | --- |
| 1 | [#85](https://github.com/yomacky95/infra-spec-kit/issues/85) 検査の再現性、[#86](https://github.com/yomacky95/infra-spec-kit/issues/86) 互換性 | 製品への影響と検査側の問題を切り分け、維持する引数、入力、判定、理由コード、JSON、終了コードを明記する |
| 2 | [#87](https://github.com/yomacky95/infra-spec-kit/issues/87) 旧版比較、[#88](https://github.com/yomacky95/infra-spec-kit/issues/88) 利用手順 | 直前の 0.6.0 と候補版を両配布形式で比較し、[架空型と Storage の設計から帳票・判定・差分まで](workflow-acceptance.md)を追える |
| 2 | [#89](https://github.com/yomacky95/infra-spec-kit/issues/89) Azure、[#90](https://github.com/yomacky95/infra-spec-kit/issues/90) 配布環境 | 模擬応答と実測、CI と .NET 未導入端末での検査を区別し、正式対応範囲と単体版の署名・公証方針を明示する |
| 2 | [#91](https://github.com/yomacky95/infra-spec-kit/issues/91) 機密情報と依存関係 | 保護対象の出力を確認し、採用する依存・同梱ランタイムの告知、脆弱性、配布条件を確認する |
| 3 | [#92](https://github.com/yomacky95/infra-spec-kit/issues/92) 公開判断 | 対象コミットで検査をやり直し、[プレビューと承認設定](tag-release.md)を確認して公開可否と根拠を記録する |
| 公開後 | [#93](https://github.com/yomacky95/infra-spec-kit/issues/93) 利用手順の確定 | 両配布先の実物を照合して導入例を更新する。マイルストーンは全件の完了を確認してから閉じる |

判定の食い違い、機密値の露出、説明のない互換性破壊、検査失敗や配布条件の不備が残れば公開を延期する。未検証の環境は正式対応に含めない。公開可と判断した後も、対象コミットのタグ作成と各配布先への公開にはそれぞれ承認が必要。

### M14 — 0.6.0 の実績

| Issue | これまでの範囲 | 追加した検査 |
| --- | --- | --- |
| [#77 機密項目と判定](https://github.com/yomacky95/infra-spec-kit/issues/77) | Storage の正常系、キー付き配列、個別の帳票と診断 | カタログなしで診断から帳票・エビデンスまで疑似秘密を検査。値の型・欠落・配列順・追加確認を保存 JSON と模擬 ARM で照合 |
| [#78 互換性と配布](https://github.com/yomacky95/infra-spec-kit/issues/78) | 0.2.0 と 0.3.1 の旧版比較、Linux x64 の Tool と6環境の単体版の個別検査 | [0.4.0 と 0.5.0 の比較](distribution.md#公開版との互換性)、[6環境での両形式の照合](distribution.md#検査モード)、各形式の Skill 上書き拒否 |

[Milestone v0.6.0](https://github.com/yomacky95/infra-spec-kit/milestone/13) の[公開準備 #81](https://github.com/yomacky95/infra-spec-kit/issues/81) に続き、[公開後の確認 #83](https://github.com/yomacky95/infra-spec-kit/issues/83) で NuGet 版と Windows x64 単体版の判定を照合した。[検証記録](development-status.md)にある通り、Windows と macOS の .NET 未導入端末での検証と、単体版の署名・公証は残っている。

### M13 — 0.5.0 の実績

[Milestone v0.5.0](https://github.com/yomacky95/infra-spec-kit/milestone/12) では、[#70](https://github.com/yomacky95/infra-spec-kit/issues/70) で[テスト報告書に設計書と同じ項目名と元のパスを表示](review.md#設計項目名で確認する)できるようにした。表示名がない場合も元のパスをたどれる。要件 ID はリソース単位で示し、要件全体の合否は推定しない。

[#72](https://github.com/yomacky95/infra-spec-kit/issues/72) で配布候補を検査し、[公開後の確認 #75](https://github.com/yomacky95/infra-spec-kit/issues/75) で .NET Tool と単体版の両方から[不一致2件と除外1件](tutorial.md#3-不一致を再現する)を再現した。カタログの有無で判定とエビデンス JSON が一致した。

### M12 — 0.4.0 の実績

[Milestone v0.4.0](https://github.com/yomacky95/infra-spec-kit/milestone/11) の目標は、**構成テスト前に設計と入力の問題をオフラインで見つけること**。[`preflight`](cli-reference.md#構成テストの事前検査) は設計 YAML 単体の検査と、[保存 JSON](offline-test.md#保存-json-の事前検査) または [Azure 対応表](azure-test.md#対応表のオフライン検査)の照合に対応。[#66](https://github.com/yomacky95/infra-spec-kit/issues/66) で[配布検査](distribution.md#検査モード)と旧版比較を行い、[v0.4.0](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.4.0) を公開した。

| 順序 | Issue | 確認した内容 |
| --- | --- | --- |
| 1 | [#57 設計と追加検査の式](https://github.com/yomacky95/infra-spec-kit/issues/57) | 設計だけで未対応の JSONPath を特定できる。実行側と同じ規則を使い、検査範囲と理由を専用 JSON とテキストで返す |
| 2a | [#58 保存 JSON](https://github.com/yomacky95/infra-spec-kit/issues/58) | 論理 ID の不足・余分・重複と意図的な除外を区別する。値は比較しない |
| 2b | [#59 Azure 対応表](https://github.com/yomacky95/infra-spec-kit/issues/59) | 対象・スコープ・API 版の対応を確認する。入力が正しい場合も認証・通信はゼロ。存在や権限は未確認と分かる |
| 3 | [#60 配布と互換性](https://github.com/yomacky95/infra-spec-kit/issues/60) | 0.2.0 の検査を保持し、0.3.1 の既存操作も比較する。新機能は .NET Tool と単体版で照合した |

[架空の型](../samples/widgets.yaml)と [Storage](../samples/storage.yaml) は保存 JSON のコピーで設定値だけを変更し、事前検査は終了 0、実際の `test` は不一致で終了 1 になることを両配布形式で確認した。事前検査の成功から、API 制約の充足や構成テストの合格を推定しない。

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

| 順序 | Issue | 確認した内容 |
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
