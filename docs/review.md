# 設計差分とテスト報告書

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

## 設計項目名で確認する（開発版）

公開版 0.4.0 では上の手順を使う。開発版はリポジトリのルートで次の例を実行する。設計書の作成に使ったカタログを渡すと、「要確認」と各リソースの判定に同じ日本語の項目名が付く。

```sh
dotnet run --project src/InfraSpecKit.Cli -- test samples/targets.yaml --snapshot samples/offline/targets-drift.json --catalog samples/catalogs --catalog-version 2026.12 --report reports/labeled.html --evidence reports/labeled.json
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
