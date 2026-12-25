# 設計差分とテスト報告書

<a id="pr-review"></a>

## PR レビューの判断表

**最初に前後の設計と証跡を照合する。** 以下は 1.8.0 の例。比較には 1.3 系以降を使う。各実行につき次の1行を、証跡と同じアクセス制限のある場所に残す。ファイル名や更新日時だけで前後を決めない。

| 順序 | 設計のコミットとファイル | 入力の出所 | 実行版 | 判定の記録 |
| --- | --- | --- | --- | --- |
| 前回 | 変更前の SHA と実行時の YAML | 保存 JSON の取得元・時点、または当時の対応表 | 当時の `--version` | 前回の `test --evidence` と終了コード |
| 今回 | レビュー対象の SHA と実行時の YAML | 今回の取得元・時点、または対応表 | 今回の `--version` | 今回の `test --evidence` と終了コード |

未コミットの変更があれば、その入力のコピーも保存する。対応が不明なら実行担当者に確認し、比較を保留する。設計が違うときは `--previous-design` に旧版、`--design` に新版を渡す。省略すると両方に新版を使うため、期待値を変えただけで「解消」と読める場合がある。[同じ前回から2通りを試す](tutorial.md#テストが合格に変わった理由を調べる)。

### 保存 JSON が残っているとき

1.7.0 以降では、前後とも保存 JSON を使用した実行に限り、[判定の再現](cli-reference.md#保存-json-から判定を再現する)を選べる。両回の設計を明示し、前回の入力を `--before-snapshot`、今回の入力を `--after-snapshot` に渡す。入力の新規保管やクラウドへの再接続は不要。

照合には現在の版を使う。食い違いがあれば指定された側の設計、保存 JSON、証跡と実行版を確認する。入力を特定できない場合は比較を保留する。一致しても、別の不一致値が同じ FAIL を生む例や、前後一式の逆転は検出できない。

### コマンドごとに終了コードを読む

| 操作と確認箇所 | 終了 0 | 終了 1 | 終了 2 |
| --- | --- | --- | --- |
| `diff` の証跡の `design.changes` | 生成成功。変更件数と範囲を読む | 使用しない | 設計・出力先・引数を確認 |
| 各回の `preflight --format json` | `ready`。値は未検査 | `invalid` は入力を直す。`incomplete` は除外理由を確認 | 読込・引数などを確認 |
| 各回の `test` の証跡の `result.summary` と `result.checks` | 全件 PASS | FAIL または SKIP を含む | ERROR または実行失敗。判定の有無と診断を確認 |
| `compare-results --format json` の `summary` と `changes` | 継続合格・解消のみ | 新規・継続の不一致または比較不能あり | 通常比較では ERROR を含む比較 JSON が出る。再現検査での ERROR・照合中止や入力・出力エラーでは結果が出ない |

入力不備を見つけたら先に直す。比較には時系列順のテスト証跡を使う。`diff --evidence` を渡すと終了 2、標準出力は空になる。結果がない場合は標準エラーと入力の種類を確認し、集計を中止する。空の出力をゼロ件に置き換えない。

### 結果から次の確認先を決める

[比較 JSON](../schemas/result-comparison.schema.json) の `summary.newFailures` が 0 でも、以下の順に確認する。複数の条件が重なるときはすべて記録する。

| 状況 | 判断と次の確認 |
| --- | --- |
| 前回だけ ERROR、今回は PASS | 通常比較は終了 2。`changes[].before` の理由を確認し、実行担当者に有効な前回の記録を依頼する。なければ今回の合格だけを報告し、解消は保留 |
| 今回の応答が欠落 | 保存 JSON で `missingResource` なら入力担当者に対象と取得結果を確認する。取得失敗を除外に変えない |
| 今回 SKIP | `excluded` の理由を対象の担当者に確認し、再検査の要否・担当と時期を記録する |
| 比較不能 | `changes[].reason` を[理由一覧](#比較不能の読み方)で確認する。`definitionChanged` は設計者に変更根拠を確認する |
| 新規・継続の不一致 | `newFailure` は今回の変更との関係を、`continuingFailure` は既知の対応状況を担当者に確認する |
| 解消・継続合格 | `resolved` は同じ検査の FAIL → PASS。`unchangedPass` と分けて記録する |

比較不能は**比較表の行数**。例えば前回の設定2件が今回はリソース単位で除外されると、前回だけの2行（`noCurrentCheck`）と SKIP の1行（`notEvaluated`）で計3行になる。今回未検証の対象は1リソース。対象数は今回の判定と対象一覧で確認する。

### PR への記入例

[販売管理の例](#前回と今回のテスト結果を比較する)を匿名化した抜粋。実 ID、実値、内部パス、対応表、生の証跡は公開コメントやログに載せない。マージの判断は各チームの基準に従う。

> **判断**　新規の不一致があり、確認を継続します。同じ設計で、前回も今回も合格6件、不一致2件、除外1件でした。
>
> **内訳**　新規1件、継続1件、解消1件、継続合格5件、比較不能1件です。除外した監視対象は両回とも未検証です。
>
> **次の確認**　構築担当者は新たに失敗した HTTPS 設定と、継続中の匿名アクセスの対応状況を確認してください。監視担当者は除外理由と再検査の要否を回答してください。必要な場合は再検査日を決め、実行担当者が再テストして結果を追記します。

## 前回と今回のテスト結果を比較する

1.3.0 以降の `compare-results` を使う。例えば、[前回の保存データ](../samples/offline/targets-drift.json)と[今回の保存データ](../samples/offline/targets-next.json)では、どちらも不一致が2件ある。どの設定に変化があったかを、保存した証跡から調べる。

[CLI をインストール](../README.md#インストール)し、[1.8.0 のソース ZIP](https://github.com/yomacky95/infra-spec-kit/archive/refs/tags/v1.8.0.zip) を展開して `samples` があるフォルダーで次のコマンドを順番に実行する。3回とも終了 1 が想定どおりの結果。出力先には未使用のファイル名を指定する。

```sh
infraspeckit test samples/targets.yaml --snapshot samples/offline/targets-drift.json --evidence reports/before.json
infraspeckit test samples/targets.yaml --snapshot samples/offline/targets-next.json --evidence reports/after.json
infraspeckit compare-results reports/before.json reports/after.json --design samples/targets.yaml --report reports/comparison.html
```

`reports/comparison.html` の「新たな不一致」から確認する。業務データ用ストレージの HTTPS 設定を調べ、継続中の匿名アクセスの不一致を追う。監視用リソースは未検証のままなので、確認が必要なら別途テストを計画する。

| 区分 | 件数 | 前回 → 今回 | この例での確認箇所 |
| --- | ---: | --- | --- |
| 新たな不一致 | 1 | PASS → FAIL | `storage-app` の `/properties/supportsHttpsTrafficOnly` |
| 継続中の不一致 | 1 | FAIL → FAIL | 同じリソースの `/properties/allowBlobPublicAccess` |
| 解消 | 1 | FAIL → PASS | 追加確認 `TAG-001` が管理担当者タグを確認できた |
| 継続合格 | 5 | PASS → PASS | リージョンや監査ログの設定など |
| 比較不能 | 1 | SKIP → SKIP | `network-monitor` は両方で除外 |

### 比較 HTML に項目名を添える

1.4.0 以降は `--report` と一緒に `--catalog` を指定できる。上の `reports/before.json` と `reports/after.json` を使い、別のファイルに出力する。1.3.0 の証跡も変換せずに使える。

```powershell
infraspeckit compare-results reports/before.json reports/after.json --design samples/targets.yaml --report reports/labeled.html --catalog samples/catalogs/storage.catalog.yaml --catalog-version 2026.12
```

「新たな不一致」に **HTTPS の必須化**、「継続中の不一致」に **Blob の匿名アクセス** と元のパスが並ぶ。「解消」の `TAG-001` は追加確認 ID のまま。継続合格5件・比較不能1件を含めて上表と同じ集計で、終了 1。名前は今回の設計を基準にしているので、前回の名称を知りたい場合は当時のカタログを参照する。

次は PowerShell で[架空型の保存データ](../samples/offline/widgets.json)をコピーし、容量だけを 0 から 10 に変える。コピー後に実行する3つの CLI コマンドの終了コードは順に 0、1、1。

```powershell
(Get-Content samples/offline/widgets.json -Raw).Replace('"capacity": 0', '"capacity": 10') | Out-File reports/widgets-next.json -Encoding utf8 -NoClobber
infraspeckit test samples/widgets.yaml --snapshot samples/offline/widgets.json --evidence reports/widget-a.json
infraspeckit test samples/widgets.yaml --snapshot reports/widgets-next.json --evidence reports/widget-b.json
infraspeckit compare-results reports/widget-a.json reports/widget-b.json --design samples/widgets.yaml --report reports/widgets.html --catalog samples/catalogs/widgets.catalog.yaml
```

「新たな不一致」の **容量** と `/properties/capacity` が同じ行にある。継続合格の `/properties/featureEnabled` は表示名が未登録のためパスで確認する。別の出力先で `--catalog` を省くと両方パスだけになる。元の指定に `--catalog-version absent` を加えると終了 2 で報告書は作られない。

### 入力の選び方

- 比較する順に `test --evidence` のファイルを2件指定する。`test --format json` 単体や `diff --evidence` は入力に使えない。既存の 1.2.0 のテスト証跡も使える。
- 両方に使った設計を `--design` に渡す。設計を改訂した場合は `--previous-design old.yaml --design new.yaml` とする。前回の実行時の設計を用意できなければ、解消の判断は保留する。証跡だけでは実行順や元の設計・対応表を証明できない。
- Azure の証跡同士では、当時のローカル対応表を `--before-bindings before.local.json --after-bindings after.local.json` で指定する。両方省略すると接続先を確認できず比較不能になる。片方のみ、不正な対応表、保存 JSON の証跡への対応表指定はエラー。認証や GET は行わない。
- 設計差分を調べる場合は [`diff` や `test --baseline`](#変更した設計をレビューする) を使う。比較時に実測値や設定値を読み直すための保存 JSON は不要。

### 比較不能の読み方

1.8.0 以降の比較 HTML では、概要にある論理 ID のリンクから該当する最初の明細へ移動できる。同じ ID に複数の理由がある場合は続く行も確認する。論理 ID は区間ごとに比較不能の行だけを対象に大小文字を区別して数える。同じ文字列でも実際の対象が変わることがある。

| 表示 | レビューでの確認先 |
| --- | --- |
| 比較不能 3行・論理 ID 1件 | 前回だけの検査と今回の SKIP が同じ ID にあるか。今回の証跡で除外の範囲を確認する |
| 比較不能 3行・論理 ID 3件 | それぞれの理由と設計差分を確認する。行数だけで原因を決めない |
| 実行全体 | 個別対象に結び付かないエラー。入力の読み取りや形式を確認する |
| 識別不能 | 保護などで ID を特定できない。ID 数が0でも対応が必要。パスだけが保護されている場合は表示可能な ID を数える |

[履歴と Markdown](cli-reference.md#history) の各行は隣接する2回の比較。FAIL → PASS → FAIL なら、同じ検査の解消と次区間の新規不一致を明細で確認する。途中に SKIP、ERROR、対象変更、記録なしが入る場合は、その前後を結んで再発や解消を判断しない。区間の行数を足して設備数にしない。要約中の設計値変更は `definitionChanged` の行数であり、全設計差分の件数は `diff` で調べる。共有前に件数の公開可否も確認する。

[判定規則](adr/0020-result-comparison.md)に従い、前後の論理 ID、パス、追加確認 ID が一致する検査を照合する。JSON の `changes[].reason` で比較不能の理由を確認できる。

| 理由 | 確認すること |
| --- | --- |
| `noPreviousCheck` / `noCurrentCheck` | 片側の判定がない。項目の追加・削除、親の不一致、除外や取得失敗を確認する |
| `notEvaluated` | 片方以上で SKIP または ERROR。実行全体やリソース単位の行は個別の検査と分けて読む |
| `sourceChanged` / `targetChanged` / `unverifiedBinding` | 取得方法、対象や環境の変更、対応表の不足を確認する |
| `definitionChanged` | 同じパスでも期待値が変わった |
| `array` / `protected` / `ambiguous` | 配列・複数候補、保護された項目、重複した判定を確認する。既定ではキー付き配列も対象。重複は片側ずつ記載する |

集計は比較表の行数。例えば前回の個別検査3件が今回はリソース全体で除外されると、今回の記録がない3行と除外1行になる。設定値、実測値、対応表の実 ID は表示しない。論理 ID やプロパティ名に秘密を含めず、共有前に確認する。

## 変更した設計をレビューする

```sh
infraspeckit diff samples/change-history.yaml samples/targets.yaml --report reports/diff.html --evidence reports/diff.json
```

引数の順序は旧版、新版。両方を検証し、リソースの論理 ID で照合する。設計差分があっても生成成功は終了 0。入力や出力のエラーは終了 2。Azure に接続しない。出力を少なくとも1つ指定する。

<a id="design-review"></a>

## 変更した設定を設計書から確認する（開発版）

1.8.0 では上の `diff` を使う。この演習は開発版のリポジトリ直下で .NET 10 SDK と PowerShell 7 を使って実行する。クラウドへの接続は不要。旧版の [widgets.yaml](../samples/widgets.yaml) に再試行回数を加えた [widgets-retry.yaml](../samples/widgets-retry.yaml) をレビューする。

```powershell
dotnet build src/InfraSpecKit.Cli -c Release
if ($LASTEXITCODE) { throw 'build failed' }
$cli = 'src/InfraSpecKit.Cli/bin/Release/net10.0/infraspeckit.dll'
$out = New-Item -ItemType Directory "reports/design-review-$([guid]::NewGuid())"
$old = 'samples/widgets.yaml'
$new = 'samples/widgets-retry.yaml'
dotnet $cli catalog scaffold $old --output "$out/draft"
dotnet $cli render $new --baseline $old --catalog "$out/draft" --output "$out/design.xlsx"
dotnet $cli render $new --baseline $old --catalog "$out/draft" --format html --output "$out/design.html"
dotnet $cli render $new --baseline $old --catalog samples/reviewed-catalogs --format test-spec --output "$out/tests.html"
dotnet $cli diff $old $new --markdown "$out/summary.md" --evidence "$out/changes.json"
$out.FullName
```

1. **変更箇所を開く。** Excel は「設計差分」シート、HTML は目次の「設計差分」を開く。「設定へ」から `/properties/retryCount` の行に移動し、値 3 と対象の論理 ID を確認する。設定行の「差分 1」から戻れる。手書きの変更履歴は別に残る。
2. **今回必要な編集を選ぶ。** ひな形では新版全体に編集候補が3件ある。追加した項目は ADD 1件、以前から未編集の2件は UPDATE。変更分は差分番号が付いた候補を数え、同じ型・版・パスは複数リソースでも重複計上しない。REVIEW は機密保護を確認してから判断する。編集は自動適用されない。
3. **再確認する項目を決める。** `tests.html` は[編集済みカタログ](../samples/reviewed-catalogs/widgets.catalog.yaml)を使うため「再試行回数」と表示され、変更1件、編集候補0件になる。テストは未実行。追加確認、要件、管理対象、配列の照合規則の変更は該当リソースで確認する。表示名の有無と API 制約の検証結果は別に読む。
4. **共有範囲を選ぶ。** `summary.md` は設計差分の集計だけを記載する。区分ごとの合計は `changes.json` の `design.changes` と一致する。設定値や ID は含まないが、件数を共有できるかは投稿前に確認する。自動投稿はしない。

### 差分件数と移動先の読み方

| 例 | 一覧と参照先 |
| --- | --- |
| `change-history.yaml` → `targets.yaml` | 計8件。追加したリソースは全体で1件。削除した `/sku` は「旧版のみ」。新版の設定行には飛ばない |
| `keyed-arrays-before.yaml` → `keyed-arrays.yaml` | 並べ替えを除いて変更1件。旧添字0から新添字1へ移動した経路の容量を確認する |
| 同じ配列位置のキーを別のものに差し替える | 同じパスでも追加1件と削除1件。追加からだけ新版へ移動できる。照合キー値は表示しない |
| 親ごとの追加や型変更 | 影響する設定行が複数でも差分は1件。新版で確認できる先頭の設定行へ移動する。保護されている子にリンクは作らない |

Excel で複数の差分が同じ見出しを指す場合、見出しから最初の差分に戻る。表示カタログ未指定、型未登録、API 版不一致は、照合できたカタログでの編集候補0件と区別する。帳票本体には新版の設計値があるため、要約と同じ範囲へ無条件に共有しない。

## 変更とテスト結果を一緒に読む

```sh
infraspeckit test samples/targets.yaml --snapshot samples/offline/targets-drift.json --baseline samples/change-history.yaml --report reports/review.html --evidence reports/evidence.json
```

1. 「要確認」で不一致、エラー、未検証を確認する。この例では `storage-app` の設定値の相違と管理担当者タグの欠落が FAIL、`network-monitor` の除外が SKIP。合格6件、不一致2件、未検証1件で終了 1 になる。
2. リソースのリンクから該当する判定に移動し、パスと追加確認 ID、理由コードを確認する。要件 ID はリソースの `design.requirements` を引き継ぐ。個別項目への要件割り当てや要件全体の合格は推定しない。
3. 「設計差分」では旧版からの変更8件と変更前後の要件を確認できる。例えば `storage-logs` の `/sku` 削除は新版の検査対象から外れたことを示す。実環境からの削除は意味しない。

`--baseline` を省略するとテスト結果だけを出力する。指定時は `--report` または `--evidence` が必要。判定と終了コードは新版と取得データの比較で決まる。[Azure 実測の準備](azure-test.md)を済ませた場合は次の例も使える。1回の実測から両ファイルを生成する。

```sh
infraspeckit test design.local.yaml --azure azure.local.json --report reports/azure.html --evidence reports/azure.json
```

## 設計項目名で確認する

0.5.0 以降で[サンプルを準備](tutorial.md#準備)し、`samples` の親フォルダーで実行する。設計書の作成に使ったカタログを渡すと、「要確認」と各リソースの判定に同じ日本語の項目名が付く。

```sh
infraspeckit test samples/targets.yaml --snapshot samples/offline/targets-drift.json --catalog samples/catalogs --catalog-version 2026.12 --report reports/labeled.html --evidence reports/labeled.json
```

この例は意図的に終了 1 になる。論理 ID のリンクから該当する判定に移動し、理由コードを確認する。

| 判定 | 論理 ID | 確認する箇所 | 理由コード | リソースの要件 ID |
| --- | --- | --- | --- | --- |
| FAIL | storage-app | Blob の匿名アクセス `/properties/allowBlobPublicAccess` | `valueMismatch` | AVL-001, SEC-001 |
| FAIL | storage-app | 追加確認 TAG-001 の `$.tags.Owner` | `notFound` | AVL-001, SEC-001 |
| SKIP | network-monitor | リソース全体。保存 JSON の `skipped` に指定 | `excluded` | MON-001 |

- 設計値の検査はプロバイダー、型、API 版が一致するカタログの `display` から、判定の JSON Pointer に完全一致する `name.ja` を使う。未登録、API 版違い、表示名のない項目はパスで確認する。名前の不足は [catalog coverage](cli-reference.md#表示名の不足を確認する) で調べられる。
- 追加確認は確認 ID と JSONPath を使う。除外したリソースの子項目の判定や、要件全体の合否は補わない。「設計差分」は従来どおり新旧のパスで読む。
- ファイルの読込失敗は `inputReadFailed`、不正な定義、候補の重複、指定版の欠落は `invalidReviewDesign`。いずれも構成取得前に終了 2。複数の版が該当するときは `--catalog-version` で選ぶ。`test` での `--catalog` は `--report` が必要。
- カタログの API 制約と組織ルールは別途 `validate` で検証する。項目名は HTML だけに加え、判定、標準出力、エビデンス JSON はそのまま維持する。値の別名や説明文は転記しない。表示名とパスに秘密を含めない。

## 差分の単位

| area | path の基準 | 比較内容 |
| --- | --- | --- |
| expected | 各リソースの expected | 設計値。通常のテスト結果と同じ JSON Pointer |
| arrayMatching | 各リソースの expected | 配列の照合規則の追加・削除・変更。キー名と実値は記録しない |
| resource | 各リソース | 名前、型、API 版、管理対象の参照、設計情報、追加確認。リソース全体の追加・削除は空のパス |
| target | 参照先の管理対象 | 1.0 の target または 1.1 の参照先の定義。影響するリソースごとに記録 |

- 新版のリソース順に続き、削除されたリソースは旧版の順に出力する。ID 変更は追加と削除。文書の metadata、changeHistory、未参照の管理対象は対象外。
- オブジェクトはキーの順序を無視し、差分のキーは序数順。配列は既定で添字で対応付ける。要件や追加確認の配列は常に添字で比較する。値は型を含めて比較し、数値は JSON の数値として比較する。
- 追加 `added`、削除 `removed`、型変更 `typeChanged` は該当する枝の先頭で1件とし、子の列挙を省く。その他の値変更は `changed`。機密キー配下の変更は親にまとめ、子のパスや型を表示しない。

## 配列の差分を確認する

[配列のキー照合](specification-format.md#配列のキー照合) を使う例。[サンプルの準備](tutorial.md#準備)を済ませ、0.2.0 以降で実行する。

```sh
infraspeckit diff samples/keyed-arrays-before.yaml samples/keyed-arrays.yaml --report reports/routes-diff.html --evidence reports/routes-diff.json
infraspeckit test samples/keyed-arrays.yaml --snapshot samples/offline/keyed-arrays.json --baseline samples/keyed-arrays-before.yaml --report reports/routes-test.html --evidence reports/routes-test.json
```

[旧版](../samples/keyed-arrays-before.yaml)から[新版](../samples/keyed-arrays.yaml)で配送先の順序を入れ替え、1件の容量を変更した。どちらの出力でも `design.changes` は `/properties/routes/1/capacity` の変更1件になる。保存 JSON は新版どおりなので構成テストは6件すべて合格する。

- 新旧で同じ配列に同じキーを指定すると、同じキーの要素を比較する。並べ替えだけなら差分はない。照合キーの値の変更は要素の追加と削除になる。
- 新版の要素順で追加・変更を示し、次に旧版の要素順で削除を示す。削除のパスは旧版、ほかは新版の添字を使う。入れ子では親を対応付けてから、各版での位置を使って子の規則を参照する。
- 規則の記載順は無視する。指定の追加・削除、キー名の変更は `area: arrayMatching` として記録し、値は添字で比較する。対象パスを移した場合は旧規則の削除と新規則の追加となる。
- 枝全体の追加・削除・型変更では、その枝の下にある規則も子の列挙から除く。機密項目の内部では差分を種類別に保護対象の親にまとめる。

## エビデンス JSON

[スキーマ](../schemas/evidence.schema.json)は同じディレクトリの [test-result.schema.json](../schemas/test-result.schema.json) を参照する。検証時は両方を同じ基準 URI で解決する。

- `source` は `design`、`snapshot`、`azure`。取得方法を示す。取得の成否は `result` で判断する。
- `design.resources` の `resourceId` で `design.changes` と `result.checks` を結合する。`previousRequirements` と `requirements` は旧版と新版の要件 ID。空配列は要件指定なし、null はその版または該当リソースがないことを示す。
- `design.changes` は比較なしで null、比較済みで差分がなければ空配列。設計比較だけの場合は `result` が null。
- `result` は [通常の判定 JSON](offline-test.md) と同一。集計単位は判定レコード。除外したリソースは SKIP 1件、取得失敗は ERROR 1件、認証失敗など実行全体のエラーは論理 ID が null の ERROR 1件。未実施の子項目を合格として補わない。

## 出力と保護

UTF-8 のローカル新規ファイルを指定する。HTML はスクリプトや外部通信を使わない。ファイル単位で一時ファイルから移動し、既存の出力は上書きしない。複数の出力を指定すると、後の保存に失敗しても先に作成したファイルが残ることがある。テスト時の保存エラーは `reportFailed`、新旧の設計が不正またはマスク後の論理 ID が衝突する場合は `invalidReviewDesign` として終了 2。入力を読めない場合は `inputReadFailed`。詳細な設計診断には `validate` を使う。

`diff` とテスト報告の出力には設定の新旧値、実測値、応答本文、対応ファイルの実 ID、入力ファイル名、生成日時を含めない。エビデンスは判定の記録であり、実測時刻・応答原本の証明や改ざん検知の機能はない。論理 ID、要件 ID、確認 ID、プロパティ名、式には秘密を書かない。出力は共有前に確認する。
