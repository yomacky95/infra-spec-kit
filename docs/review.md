# 設計差分とテスト報告書

## 前回と今回のテスト結果を比較する

1.3.0 以降の `compare-results` を使う。例えば、[前回の保存データ](../samples/offline/targets-drift.json)と[今回の保存データ](../samples/offline/targets-next.json)では、どちらも不一致が2件ある。どの設定に変化があったかを、保存した証跡から調べる。

[CLI をインストール](../README.md#インストール)し、[1.3.0 のソース ZIP](https://github.com/yomacky95/infra-spec-kit/archive/refs/tags/v1.3.0.zip) を展開して `samples` があるフォルダーで次のコマンドを順番に実行する。3回とも終了 1 が想定どおりの結果。出力先には未使用のファイル名を指定する。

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

**1.4.0 向け開発版の演習**。公開版 1.3.0 の証跡をそのまま使える。開発版のリポジトリ直下で、上の `reports/before.json` と `reports/after.json` を用意する。.NET 10 SDK と PowerShell を使い、新しいファイル名で出力する。

```powershell
dotnet run --project src/InfraSpecKit.Cli -- compare-results reports/before.json reports/after.json --design samples/targets.yaml --report reports/labeled.html --catalog samples/catalogs/storage.catalog.yaml --catalog-version 2026.12
```

「新たな不一致」に **HTTPS の必須化**、「継続中の不一致」に **Blob の匿名アクセス** と元のパスが並ぶ。「解消」の `TAG-001` は追加確認 ID のまま。継続合格5件・比較不能1件を含めて上表と同じ集計で、終了 1。名前は今回の設計を基準にしているので、前回の名称を知りたい場合は当時のカタログを参照する。

次は[架空型の保存データ](../samples/offline/widgets.json)をコピーし、容量だけを 0 から 10 に変える。コピー後に実行する3つの CLI コマンドの終了コードは順に 0、1、1。

```powershell
(Get-Content samples/offline/widgets.json -Raw).Replace('"capacity": 0', '"capacity": 10') | Out-File reports/widgets-next.json -Encoding utf8 -NoClobber
dotnet run --project src/InfraSpecKit.Cli -- test samples/widgets.yaml --snapshot samples/offline/widgets.json --evidence reports/widget-a.json
dotnet run --project src/InfraSpecKit.Cli -- test samples/widgets.yaml --snapshot reports/widgets-next.json --evidence reports/widget-b.json
dotnet run --project src/InfraSpecKit.Cli -- compare-results reports/widget-a.json reports/widget-b.json --design samples/widgets.yaml --report reports/widgets.html --catalog samples/catalogs/widgets.catalog.yaml
```

「新たな不一致」の **容量** と `/properties/capacity` が同じ行にある。継続合格の `/properties/featureEnabled` は表示名が未登録のためパスで確認する。別の出力先で `--catalog` を省くと両方パスだけになる。元の指定に `--catalog-version absent` を加えると終了 2 で報告書は作られない。

### 入力の選び方

- 比較する順に `test --evidence` のファイルを2件指定する。`test --format json` 単体や `diff --evidence` は入力に使えない。既存の 1.2.0 のテスト証跡も使える。
- 両方に使った設計を `--design` に渡す。設計を改訂した場合は `--previous-design old.yaml --design new.yaml` とする。前回の実行時の設計を用意できなければ、解消の判断は保留する。証跡だけでは実行順や元の設計・対応表を証明できない。
- Azure の証跡同士では、当時のローカル対応表を `--before-bindings before.local.json --after-bindings after.local.json` で指定する。両方省略すると接続先を確認できず比較不能になる。片方のみ、不正な対応表、保存 JSON の証跡への対応表指定はエラー。認証や GET は行わない。
- 設計差分を調べる場合は [`diff` や `test --baseline`](#変更した設計をレビューする) を使う。比較時に実測値や設定値を読み直すための保存 JSON は不要。

### 比較不能の読み方

[判定規則](adr/0020-result-comparison.md)に従い、前後の論理 ID、パス、追加確認 ID が一致する検査を照合する。JSON の `changes[].reason` で比較不能の理由を確認できる。

| 理由 | 確認すること |
| --- | --- |
| `noPreviousCheck` / `noCurrentCheck` | 片側の判定がない。項目の追加・削除、親の不一致、除外や取得失敗を確認する |
| `notEvaluated` | 片方以上で SKIP または ERROR。実行全体やリソース単位の行は個別の検査と分けて読む |
| `sourceChanged` / `targetChanged` / `unverifiedBinding` | 取得方法、対象や環境の変更、対応表の不足を確認する |
| `definitionChanged` | 同じパスでも期待値が変わった |
| `array` / `protected` / `ambiguous` | 配列・複数候補、保護された項目、重複した判定を確認する。キー付き配列も対象。重複は片側ずつ記載する |

集計は比較表の行数。例えば前回の個別検査3件が今回はリソース全体で除外されると、今回の記録がない3行と除外1行になる。設定値、実測値、対応表の実 ID は表示しない。論理 ID やプロパティ名に秘密を含めず、共有前に確認する。

## 変更した設計をレビューする

```sh
infraspeckit diff samples/change-history.yaml samples/targets.yaml --report reports/diff.html --evidence reports/diff.json
```

引数の順序は旧版、新版。両方を検証し、リソースの論理 ID で照合する。設計差分があっても生成成功は終了 0。入力や出力のエラーは終了 2。Azure に接続しない。出力を少なくとも一方指定する。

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

UTF-8 のローカル新規ファイルを指定する。HTML はスクリプトや外部通信を使わない。ファイル単位で一時ファイルから移動し、既存の出力は上書きしない。両方を指定して2件目の保存が失敗した場合、1件目が残ることがある。テスト時の保存エラーは `reportFailed`、新旧の設計が不正またはマスク後の論理 ID が衝突する場合は `invalidReviewDesign` として終了 2。入力を読めない場合は `inputReadFailed`。詳細な設計診断には `validate` を使う。

出力には設定の新旧値、実測値、応答本文、対応ファイルの実 ID、入力ファイル名、生成日時を含めない。エビデンスは判定の記録であり、実測時刻・応答原本の証明や改ざん検知の機能はない。論理 ID、要件 ID、確認 ID、プロパティ名、式には秘密を書かない。出力は共有前に確認する。
