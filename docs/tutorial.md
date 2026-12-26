# 初めての InfraSpecKit

注文受付の設計で合格と不一致を試し、設定項目に日本語の名前を付けて Excel と HTML を作ります。後半は販売管理システムの匿名サンプルを使って、不一致の調査と再テストを行います。Azure には接続しません。

[インストール手順](../README.md#インストール)から実行方法を選びます。以下は .NET Tool 版の例です。`dnx` では先頭の `infraspeckit` を `dnx infraspeckit@1.9.0 --` に、単体版では実行ファイルのパスに置き換えます。`infraspeckit --version` の出力が `1.9.0+e4e0de6` で始まることを確認します。

## AI エージェントにパラシを依頼する場合

作業フォルダーで次のコマンドを実行し、Codex、Claude Code、GitHub Copilot から選びます。CLI のみで試す方は次の節に進んでください。

```sh
infraspeckit skill install
```

プロジェクトを開き直し、「ストレージアカウント1つ分のパラシを作って。東日本、Standard ZRS、HTTPS 必須」「同じ内容を HTML で作って」と依頼できます。設計 YAML と保存 JSON があれば「この2ファイルでインフラ単体テストをして」と依頼できます。導入先や上書き保護については [Skill の説明](cli-reference.md#プロジェクトに-skill-を導入する)を参照してください。

## 不一致を試す

新規または空の `demo` フォルダーを指定します。README で生成済みの場合は、`demo` の親フォルダーで最後の `preflight` と `test` の2行を実行します。

```sh
infraspeckit init --output demo
infraspeckit validate demo/design.yaml
infraspeckit render demo/design.yaml --format html --output demo/design.html
infraspeckit preflight demo/design.yaml --snapshot demo/snapshot.json
infraspeckit test demo/design.yaml --snapshot demo/snapshot.json
```

`demo/design.html` を開くと、注文を同時に10件まで受け付ける設計を確認できます。`preflight` は設計と保存データの対応を確認し、`ready` と `Test not run.` を表示します。次の `test` が値を比較し、2件合格で終了 0 になります。

1. 演習用の `demo/snapshot.json` だけを開き、`"capacity": 10` を `"capacity": 11` に変更します。
2. 最後の2行を再実行します。保存データの対象は同じなので `preflight` は引き続き `ready` になります。`test` では `orders` の `/properties/capacity` が `valueMismatch` となり、1件合格、1件不一致で終了 1 になります。
3. 値を 10 に戻して再実行し、再び合格することを確認します。実際の検査では元の保存データを編集しないでください。

## 表示カタログを生成する

README で `demo/catalogs` を生成済みなら、[表示名の編集](#注文受付の表示名を編集する)に進んでください。

```sh
infraspeckit catalog scaffold demo/design.yaml --output demo/catalogs
infraspeckit catalog plan demo/design.yaml --catalog demo/catalogs
infraspeckit catalog coverage demo/design.yaml --catalog demo/catalogs
```

ひな形は `demo/catalogs/001-widgets.catalog.yaml` です。項目名がまだパスのままなので、`plan` は `UPDATE` を2件、`coverage` は `missing 2/2` と2つのパスを表示し、どちらも終了 1 になります。

## 注文受付の表示名を編集する

ひな形を開き、`display:` から末尾までを次の内容に置き換え、UTF-8 で **`demo/orders.yaml`** に別名保存します。先頭の型や API 版と各 `path` はそのまま残します。

```yaml
display:
  - path: "/properties/capacity"
    name: {ja: "同時に受け付ける注文数"}
  - path: "/properties/publicAccess"
    name: {ja: "外部からのアクセス"}
    valueLabels:
      - {value: false, label: "許可しない"}
      - {value: true, label: "許可する"}
```

以降の `--catalog` には編集済みのファイルを指定します。

```sh
infraspeckit catalog plan demo/design.yaml --catalog demo/orders.yaml
infraspeckit catalog coverage demo/design.yaml --catalog demo/orders.yaml
infraspeckit render demo/design.yaml --catalog demo/orders.yaml --output demo/orders.xlsx
infraspeckit render demo/design.yaml --catalog demo/orders.yaml --format html --output demo/orders.html
```

`plan` は `No edits needed.`、`coverage` は `missing 0/2` と `complete` を表示し、どちらも終了 0 になります。Excel の「widgets」シートと HTML の「orders-demo」で次の2行を確認してください。

| 設定項目 | 帳票の設計値 | 設計 YAML の値 |
| --- | --- | --- |
| 同時に受け付ける注文数 | 10 | `10` |
| 外部からのアクセス | 許可しない | `false` |

表示名と値の読み方はカタログ、設定値は設計 YAML で管理します。設計に項目を追加したら同じ `catalog coverage` で命名が必要なパスを確認できます。ひな形を再生成する場合は別の空のフォルダーを使ってください。

### 表示名と API 定義の違いを確かめる

```sh
infraspeckit validate demo/design.yaml --catalog demo/orders.yaml --format json
```

表示名が揃っても `unregisteredPaths` には2項目が残ります。このカタログには API の型や制約を定義していないためです。`--strict` を付けると両項目に ISK406 が出ます。[カタログの仕様](catalog-format.md)で表示、型、組織ルールの書き分けを確認できます。

ここからは別の設計を使い、複数のリソースを持つ販売管理システムを検査します。

## 準備

[1.9.0 のソース ZIP](https://github.com/yomacky95/infra-spec-kit/archive/refs/tags/v1.9.0.zip) を展開し、`samples` と `providers` が並ぶフォルダーを開きます。生成先は `reports/tutorial/` です。再実行するときは未使用のファイル名を指定してください。

## 1. 何を検査するのかを決める

[targets.yaml](../samples/targets.yaml) は、業務データ・監査ログ・ネットワーク監視を別々の管理対象に割り当てた設計 1.1 の例です。最初のリソースに注目してください。

| YAML の位置 | 例 | 意味 |
| --- | --- | --- |
| `resources[].id` | `storage-app` | 設計と保存 JSON をつなぐ論理 ID |
| `target` | `business` | 対象のサブスクリプションやリソースグループを定義した参照先 |
| `design.requirements` | `AVL-001`、`SEC-001` | リソースの設計根拠となる要件 |
| `expected.properties.allowBlobPublicAccess` | `false` | 値と型を含めて照合する項目 |
| `assertions` | `TAG-001` | `$.tags.Owner` が存在するかを確認する追加条件 |

```sh
infraspeckit validate samples/targets.yaml --providers providers --format json
```

`valid` が true、`diagnostics` が空なら、構造と参照の検証に成功しています。環境変数形式のサブスクリプション ID は展開されません。管理対象が1つなら [1.0 の例](../samples/storage.yaml)も使えます。

## 2. 設計レビュー用の資料を作る

```sh
infraspeckit render samples/targets.yaml --catalog samples/catalogs --output reports/tutorial/parameters.xlsx
infraspeckit render samples/targets.yaml --catalog samples/catalogs --format html --output reports/tutorial/design.html
infraspeckit render samples/targets.yaml --catalog samples/catalogs --format test-spec --output reports/tutorial/spec.html
```

- Excel の「管理対象一覧」で対象を確認し、「リソース一覧」から同じ型の2つのストレージを見比べます。「API参照」で元のパスを確認できます。
- HTML 設計書の「要件対応表」から `SEC-001` をたどると、業務データと監査ログの該当箇所へ移動できます。
- テスト仕様書の `TAG-001` はまだ未実行です。次の手順で保存 JSON を照合します。

「ストレージ アカウント」シートの印刷プレビューを開き、業務データの `storage-app` と監査ログの `storage-logs` が別々のページにあることを確認します。監査ログのページでは、管理対象「監査ログ」、リソース名 `stsamplelogs001` と「最小 TLS バージョン」の設計値 `TLS 1.2` を一緒に読めます。長い設定表は[続きのページにも名前と論理 ID が入ります](cli-reference.md#設定表の印刷)。

未登録パスが表示されたら、カタログがその設定の型や制約を定義しているか確認します。表示名が付いていても型が未定義の場合があります。

## 3. 不一致を再現する

まず、保存データの検査対象を確認します。

```sh
infraspeckit preflight samples/targets.yaml --snapshot samples/offline/targets-drift.json --format json
```

終了 1 の `incomplete` は意図的な除外があることを示します。`excluded` の位置 `/resources/2` は設計の3件目 `network-monitor` です。この演習では除外を確認したうえで、残る2つのリソースを比較します。

```sh
infraspeckit test samples/targets.yaml --snapshot samples/offline/targets-drift.json --catalog samples/catalogs --report reports/tutorial/review.html --evidence reports/tutorial/evidence.json
```

このコマンドは意図的に終了コード 1 を返します。PowerShell では直後に `$LASTEXITCODE`、bash では `echo $?` で確認できます。

```text
Result FAIL | PASS 6 FAIL 2 ERROR 0 SKIP 1
```

手順2と同じカタログを指定したので、`review.html` の「要確認」に設計書の項目名と元のパスが並びます。論理 ID `storage-app` を選び、詳細の理由コードを確認してから、[保存データ](../samples/offline/targets-drift.json)と設計を見比べてください。

| 対象 | 判定 | 調査のポイント |
| --- | --- | --- |
| `storage-app` の「Blob の匿名アクセス」 | FAIL | `valueMismatch`。`/properties/allowBlobPublicAccess` が設計では false、保存データでは true |
| `storage-app` の追加確認 `TAG-001` | FAIL | `notFound`。`$.tags.Owner` がない |
| `network-monitor` 全体 | SKIP | `excluded`。保存データの `skipped` に指定されている |
| `storage-logs` | PASS 3件 | 監査ログ側の3項目が設計と一致 |

`AVL-001`、`SEC-001` は `storage-app` に関連する要件です。個々の判定から要件全体の合否は判断できません。表示名がない項目は元のパスで確認できます。[報告書の読み方](review.md#設計項目名で確認する)も参照してください。

実際の調査では、まずデータの対象と採取時点を確認します。不一致を解消するために設計値を無断で書き換えないでください。

### 不一致の件数が同じときに内訳を比べる

手順3の `evidence.json` を前回の証跡として使います。[今回の保存データ](../samples/offline/targets-next.json)で同じ設計をテストし、2つの証跡を古い順に渡します。次の2行はどちらも終了 1 になります。

```sh
infraspeckit test samples/targets.yaml --snapshot samples/offline/targets-next.json --evidence reports/tutorial/next.json
infraspeckit compare-results reports/tutorial/evidence.json reports/tutorial/next.json --design samples/targets.yaml --report reports/tutorial/comparison.html --catalog samples/catalogs
```

両方とも不一致は2件です。`comparison.html` を開き、手順3の報告書と同じ項目名で変化を追います。

| 区分 | 検査項目 | 前回 → 今回 |
| --- | --- | --- |
| 新たな不一致 | HTTPS の必須化（`/properties/supportsHttpsTrafficOnly`） | PASS → FAIL |
| 継続中の不一致 | Blob の匿名アクセス（`/properties/allowBlobPublicAccess`） | FAIL → FAIL |
| 解消 | 追加確認 `TAG-001`（`$.tags.Owner`） | FAIL → PASS |

残りは継続合格5件と、両方で除外した `network-monitor` の比較不能1件です。表示名は今回の設計に対応するカタログから取得します。[一部の項目にだけ名前がある場合](review.md#比較-html-に項目名を添える)も、元のパスで検査を追えます。

実際の運用では、証跡と一緒に実行時の設計を保存してください。[前回の設計が異なる場合や Azure の証跡を比較する場合](review.md#前回と今回のテスト結果を比較する)も、比較はオフラインで行えます。

## 4. 自分で判定を変えてみる

匿名データだけを使った演習です。`reports/tutorial/` に次のファイルを UTF-8 で **confirmed.json** として保存します。確認する変更は、匿名アクセスの設定、Owner の追加、監視リソースの検査対象への復帰です。

```json
{
  "resources": {
    "storage-app": {
      "location": "japaneast",
      "sku": { "name": "Standard_ZRS" },
      "properties": { "allowBlobPublicAccess": false, "supportsHttpsTrafficOnly": true },
      "tags": { "Owner": "Demo" }
    },
    "storage-logs": {
      "location": "japaneast",
      "properties": { "publicNetworkAccess": "Disabled", "minimumTlsVersion": "TLS1_2" }
    },
    "network-monitor": { "properties": { "capacity": 10 } }
  }
}
```

```sh
infraspeckit test samples/targets.yaml --snapshot reports/tutorial/confirmed.json --catalog samples/catalogs --report reports/tutorial/confirmed.html
```

全9件が PASS になります。次に `10` を文字列の `"10"` に変え、別の出力名で実行してみてください。数値と文字列は別の型なので、`typeMismatch` になります。実際のエビデンスは編集せず、再取得したデータを使ってください。

<a id="design-review"></a>

## 5. 設計変更を比較する

[change-history.yaml](../samples/change-history.yaml) を旧版とみなし、監査ログだけの設計から3リソースに増えた場合を調べます。

```sh
infraspeckit diff samples/change-history.yaml samples/targets.yaml --report reports/tutorial/changes.html --markdown reports/tutorial/summary.md
infraspeckit render samples/targets.yaml --baseline samples/change-history.yaml --catalog samples/catalogs --output reports/tutorial/changes.xlsx
infraspeckit render samples/targets.yaml --baseline samples/change-history.yaml --catalog samples/catalogs --format test-spec --output reports/tutorial/tests.html
infraspeckit render samples/change-history.yaml --catalog samples/catalogs --output reports/tutorial/history.xlsx
```

1. `summary.md` で追加4件、削除3件、変更1件の計8件を確認します。`diff` は差分があっても出力に成功すると終了 0 です。
2. `changes.xlsx` の「設計差分」を開きます。`storage-logs` の `/sku` は「旧版のみ」です。新版の検査対象から外れたことを示し、実環境の削除は確認していません。`history.xlsx` の「変更履歴」は旧版の YAML に記入した経緯です。
3. `tests.html` で変更した対象の確認項目をたどります。テストはまだ実行していません。PR に件数を共有する場合は、設計値を含む帳票と要約の共有範囲を分けてください。

[設定の追加と表示名の編集](review.md#design-review)も試せます。[設計差分と実測結果を同時に出力](review.md)することもできます。

### テストが合格に変わった理由を調べる

前回は容量の期待値が 0、保存データが 10 で不一致でした。今回のテストを合格にする二つの例を、同じ前回の証跡から比べます。A と B は独立した例です。**比較する順序は「前回 → A」と「前回 → B」** です。

[1.9.0 のソース ZIP](https://github.com/yomacky95/infra-spec-kit/archive/refs/tags/v1.9.0.zip) を展開し、`samples` がある場所で以下の PowerShell を実行します。新しい作業先に[設計](../samples/widgets.yaml)と[保存データ](../samples/offline/widgets.json)のコピーを作ります。既に `reports/pr-review` がある場合は別の作業先で始めてください。

```powershell
New-Item -ItemType Directory -Path reports/pr-review -ErrorAction Stop | Out-Null
[System.IO.File]::Copy("$PWD/samples/widgets.yaml", "$PWD/reports/pr-review/original.yaml")
[System.IO.File]::Copy("$PWD/samples/offline/widgets.json", "$PWD/reports/pr-review/fixed.json")
(Get-Content samples/offline/widgets.json -Raw -Encoding utf8).Replace('"capacity": 0', '"capacity": 10') |
    Out-File reports/pr-review/observed.json -Encoding utf8 -NoClobber
(Get-Content samples/widgets.yaml -Raw -Encoding utf8).Replace('capacity: 0', 'capacity: 10') |
    Out-File reports/pr-review/revised.yaml -Encoding utf8 -NoClobber
Push-Location reports/pr-review
```

表のファイル名は移動先の `reports/pr-review` からの相対パスです。演習ではすべて `v1.9.0`（`e4e0de6`）のサンプルを使い、上の置換だけを加えます。`infraspeckit --version` で実行版を記録します。実際のレビューでは各回のコミットと入力の出所も個別に残します。[記録項目と判断表](review.md#pr-review)を参照してください。

| 実行順 | 設計 | 保存データの出所 | テスト証跡 |
| --- | --- | --- | --- |
| 前回 | `original.yaml` | 容量だけ 10 にした `observed.json` | `before.json` |
| 今回 A | `original.yaml` | 元の保存データのコピー `fixed.json` | `fixed-test.json` |
| 今回 B | 期待値だけ 10 にした `revised.yaml` | 前回と同じ `observed.json` | `revised-test.json` |

次のコマンドは1行ずつ実行し、毎回直後に終了コード（PowerShell では `$LASTEXITCODE`）を確認します。想定外の結果が出たら、出力を使い回さずに原因を確認してください。

**前回の不一致を記録する**

```sh
infraspeckit preflight original.yaml --snapshot observed.json --format json
infraspeckit test original.yaml --snapshot observed.json --evidence before.json
```

事前検査は `ready`（終了 0）です。値を照合すると容量だけが `valueMismatch` で、合格1件・不一致1件（終了 1）になります。

**A　設計を固定して保存データだけを変える**

```sh
infraspeckit diff original.yaml original.yaml --evidence fixed-diff.json
infraspeckit preflight original.yaml --snapshot fixed.json --format json
infraspeckit test original.yaml --snapshot fixed.json --evidence fixed-test.json
infraspeckit compare-results before.json fixed-test.json --previous-design original.yaml --design original.yaml --format json
```

4回とも終了 0 です。`fixed-diff.json` の `design.changes` は空で、今回のテストは2件合格。比較は容量が `resolved`、もう1件が `unchangedPass` です。ここでの解消は同じ検査が FAIL から PASS に変わったことを示します。実環境を修正した証明にはなりません。

**B　保存データを固定して期待値だけを変える**

```sh
infraspeckit diff original.yaml revised.yaml --evidence revised-diff.json
infraspeckit preflight revised.yaml --snapshot observed.json --format json
infraspeckit test revised.yaml --snapshot observed.json --evidence revised-test.json
infraspeckit compare-results before.json revised-test.json --previous-design original.yaml --design revised.yaml --format json
```

終了コードは順に 0、0、0、1 です。`revised-diff.json` の `design.changes` に容量の変更が1件あります。今回も2件合格ですが、比較では容量が `incomparable`（理由 `definitionChanged`）、継続合格1件、解消0件です。設計者に期待値を変えた根拠を確認します。

B で `--previous-design` を省くと、新設計が前回にも適用され、この例では誤って解消1件と読めます。証跡には元の期待値が含まれません。前回の設計が特定できない場合は比較を保留してください。実データの値を合わせるために設計や証跡を編集しないでください。

<a id="replay"></a>

**任意の追加演習　判定を再現する**

1.7.0 以降を使います。`infraspeckit compare-results --help` に `--before-snapshot` と `--after-snapshot` がある場合は、同じ作業先で A と B の入力を照合できます。

```sh
infraspeckit compare-results before.json fixed-test.json --previous-design original.yaml --design original.yaml --before-snapshot observed.json --after-snapshot fixed.json --format json
infraspeckit compare-results before.json revised-test.json --previous-design original.yaml --design revised.yaml --before-snapshot observed.json --after-snapshot observed.json --format json
```

1行目は解消1件（終了 0）、2行目は設計変更による比較不能1件（終了 1）です。両方とも照合には成功しています。次は B の前回の設計だけを意図的に取り違えてみます。

```sh
infraspeckit compare-results before.json revised-test.json --previous-design revised.yaml --design revised.yaml --before-snapshot observed.json --after-snapshot observed.json --format json
```

前回の証跡は FAIL ですが、今回の設計で再実行すると PASS になります。前回の入力を確認するよう標準エラーに表示され、終了 2 で止まります。比較 JSON は出ません。実務では検査を外して続行せず、[実行時の記録](review.md#pr-review)を確認します。

演習が終わったら PowerShell で `Pop-Location` を実行し、元のフォルダーに戻ります。

## 6. 自分のリソースに応用する

架空の [widgets.yaml](../samples/widgets.yaml) と [表示・制約の例](../samples/catalogs/widgets.catalog.yaml) を開いてください。カタログを使わずに基本検証と保存データの照合ができます。組織のルールを加える場合は次の例を試します。

```sh
infraspeckit validate samples/widgets.yaml --catalog samples/catalogs --format json
infraspeckit validate samples/widgets-strict.yaml --catalog samples/catalogs --strict
infraspeckit validate samples/invalid-policy.yaml --catalog samples/catalogs
```

最初の例は `featureEnabled` が未登録です。2番目はカタログに登録した項目だけなので厳密検証にも合格します。最後は API が許可する値を組織のポリシーが禁止しており、ISK405 で終了 1 になります。

## 7. 配列の順序を変えても同じ配送先を追跡する

[配送の設計](../samples/keyed-arrays.yaml)では、配送先を名前で照合します。[保存データ](../samples/offline/keyed-arrays.json)では配送先の順序が逆です。

```sh
infraspeckit test samples/keyed-arrays.yaml --snapshot samples/offline/keyed-arrays.json --baseline samples/keyed-arrays-before.yaml --report reports/tutorial/routes.html
```

新版の設計と保存データは一致し、6件すべてが合格します。一方、報告書の[設計差分](review.md#配列の差分を確認する)には旧版から容量を変更した1件が残ります。順序も検査したい配列には `arrayMatching` を指定しません。

## 発展編 既存のカタログを手直しする

1.9.0 の `catalog plan` で設計変更後の編集箇所を確認します。[ソース ZIP](https://github.com/yomacky95/infra-spec-kit/archive/refs/tags/v1.9.0.zip) を展開し、`samples` があるフォルダーで実行します。ビルドは不要です。Azure への接続は不要です。出力先の `reports/catalog-edit` は未使用のフォルダー名にしてください。

### 1. 変更した設計から不足を探す

[widgets.yaml](../samples/widgets.yaml) のコピーに `retryCount: 3` を加えた[設計](../samples/widgets-retry.yaml)と、対応する[保存 JSON](../samples/offline/widgets-retry.json)を用意しました。[元のカタログ](../samples/catalogs/widgets.catalog.yaml)には「容量」だけが登録されています。

```sh
infraspeckit catalog plan samples/widgets-retry.yaml --catalog samples/catalogs/widgets.catalog.yaml
```

```text
azure | Example.Provider/widgets | API 2099-01-01 | catalog 2026.12
  ADD     /properties/featureEnabled
  ADD     /properties/retryCount
```

終了 1 は確認する項目があるという意味です。以前から名前がなかった `featureEnabled` と、追加した `retryCount` の両方が出ます。コマンドはファイルを変更しません。

### 2. 表示名だけを補う

手で試す場合は元のカタログを別の作業フォルダーにコピーし、`display` の「容量」の後、`policy:` の直前に次の4行を挿入します。英語名、分類、順序、型や制約はそのまま残します。

```yaml
  - path: /properties/featureEnabled
    name: {ja: 機能の有効化}
  - path: /properties/retryCount
    name: {ja: 再試行回数}
```

以下は[編集済みの見本](../samples/reviewed-catalogs/widgets.catalog.yaml)を使います。自分で編集した場合は `--catalog` の引数をコピー先のファイルに替えてください。同じ型・版の2ファイルを一つの検索先に入れると重複エラーになります。

```sh
infraspeckit catalog plan samples/widgets-retry.yaml --catalog samples/reviewed-catalogs/widgets.catalog.yaml
infraspeckit catalog coverage samples/widgets-retry.yaml --catalog samples/reviewed-catalogs/widgets.catalog.yaml
infraspeckit validate samples/widgets-retry.yaml --catalog samples/reviewed-catalogs/widgets.catalog.yaml --strict
```

再度の `plan` は `No edits needed.`、`coverage` は `missing 0/3` で、どちらも終了 0 です。`validate --strict` は2件の ISK406 で終了 1 のままです。日本語名を足しても API の定義は増えません。

### 3. 帳票と判定を照合する

```sh
infraspeckit render samples/widgets-retry.yaml --catalog samples/reviewed-catalogs/widgets.catalog.yaml --output reports/catalog-edit/design.xlsx
infraspeckit render samples/widgets-retry.yaml --catalog samples/reviewed-catalogs/widgets.catalog.yaml --format html --output reports/catalog-edit/design.html
infraspeckit test samples/widgets-retry.yaml --snapshot samples/offline/widgets-retry.json --catalog samples/catalogs/widgets.catalog.yaml --report reports/catalog-edit/before.html --evidence reports/catalog-edit/before.json
infraspeckit test samples/widgets-retry.yaml --snapshot samples/offline/widgets-retry.json --catalog samples/reviewed-catalogs/widgets.catalog.yaml --report reports/catalog-edit/after.html --evidence reports/catalog-edit/after.json
```

Excel と HTML 設計書で「容量」「機能の有効化」「再試行回数」を探します。`after.html` の「判定の詳細」では同じ名前の横に元のパスがあります。設計と保存 JSON は同じなので、編集前後で3件とも合格し、エビデンス JSON も一致します。

| 設計とカタログ | 表示名の不足 | 厳密検証での API 未登録 |
| --- | --- | --- |
| 架空型・編集前 | 2/3 | 2件 |
| 架空型・編集後 | 0/3 | 2件 |
| [Storage](../samples/storage.yaml) と[対応カタログ](../samples/catalogs/storage.catalog.yaml) | 0/7 | 4件 |

実際の設計では [編集区分と終了コード](cli-reference.md#表示カタログの編集箇所を確認する) を確認してください。型や API 版が違う場合は別の版から表示名を流用せず、保護された項目には秘密を書かないでください。

<a id="開発版で編集案を読み分ける"></a>

## JSON で編集案を読み分ける

1.5.0 から、同じ設定でもカタログの記載によって編集案がどう変わるかを JSON で確認できます。[1.9.0 のソース ZIP](https://github.com/yomacky95/infra-spec-kit/archive/refs/tags/v1.9.0.zip) を展開し、`samples` があるフォルダーで実行します。作業用に空の `reports/plan` を用意してください。1.4.0 では上のテキストの演習を使います。

```sh
infraspeckit catalog plan samples/widgets.yaml --catalog samples/catalogs/widgets.catalog.yaml --format json
```

最初は終了 1 で、[編集案](cli-reference.md#編集案の-json)の `/properties/featureEnabled` は `add` です。[元のカタログ](../samples/catalogs/widgets.catalog.yaml)を新しい `reports/plan/draft.yaml` にコピーし、`display` の末尾（`policy:` の直前）に次の2行を追加します。

```yaml
  - path: /properties/featureEnabled
    name: {en: Feature}
```

```sh
infraspeckit catalog plan samples/widgets.yaml --catalog reports/plan/draft.yaml --format json
infraspeckit catalog coverage samples/widgets.yaml --catalog reports/plan/draft.yaml --format json
```

英語名だけがあるので今度は `update` です。次にこのコピーの既存の `policy` 一覧の末尾に次の1行を足し、同じ2コマンドを繰り返します。

```yaml
  - {path: /properties/featureEnabled, sensitive: true}
```

不足パスは同じ1件ですが、編集案は `review` に変わります。ここで自動処理を止め、表示してよい項目名を担当者に確認します。`notFound` や `apiVersionMismatch` なら、編集する前に対象の型と API 版を確認します。

この架空の例では「機能の有効化」と表示できるとします。確認用に別名の `reports/plan/reviewed.yaml` へコピーし、英語名と機密指定を残して `name: {en: Feature, ja: 機能の有効化}` に変更します。

```sh
infraspeckit catalog plan samples/widgets.yaml --catalog reports/plan/reviewed.yaml --format json
```

終了 0、`complete`、`edits` が空なら完了です。終了 2 なら入力と引数を確認し、編集を進めないでください。

## 困ったとき

| 現象 | 次に確認すること |
| --- | --- |
| ISK001 / ISK003 | 入力が UTF-8 のローカルファイルか、出力の拡張子と未使用のファイル名を確認 |
| ISK406 | 厳密検証で未登録のパスを確認し、必要なカタログ定義を追加 |
| `missingResource` | 設計と保存 JSON の論理 ID が大文字小文字まで一致しているかを確認 |
| `reportFailed` | 保存先と権限を確認し、新規ファイル名で再実行 |
| 終了 2 | [診断一覧](validation-rules.md) または [テスト理由コード](offline-test.md) を確認 |

実環境に進む場合は [Azure 実測手順](azure-test.md) で必要な権限と対象を確認してください。サンプルの架空リソースは実測用ではありません。

<a id="history"></a>

## 並べ替えから除外までを追う（1.8.0 以降）

架空の配信経路2件を4回検査します。どの経路の容量が直り、どこで別の不一致が起きたかを確認します。

[1.9.0 のソース ZIP](https://github.com/yomacky95/infra-spec-kit/archive/refs/tags/v1.9.0.zip) を展開し、`samples` があるフォルダーで PowerShell 7 を開きます。以下はインストール済みの .NET Tool を使います。単体版では先頭の行を `$cli = 'C:\tools\infraspeckit.exe'` のように実行ファイルの絶対パスに変更してください。

```powershell
$cli = (Get-Command infraspeckit -CommandType Application -ErrorAction Stop).Source
$out = New-Item -ItemType Directory "reports/history-$([guid]::NewGuid())"
Copy-Item samples/keyed-arrays.yaml "$out/a.yaml"
Copy-Item samples/offline/keyed-arrays.json "$out/b.json"
Push-Location $out
try {
    # この演習では不一致や除外による終了 1 を受け取り、各回の結果を検査する。
    $previousPreference = $PSNativeCommandUseErrorActionPreference
    $PSNativeCommandUseErrorActionPreference = $false
    $yaml = Get-Content a.yaml -Raw
    $yaml.Replace('east, capacity: 10','swap').Replace('west, capacity: 20','east, capacity: 10').Replace('swap','west, capacity: 20') | Set-Content b.yaml
    $good = Get-Content b.json -Raw
    $good.Replace('"capacity": 10','"capacity": 11') | Set-Content a.json
    $good.Replace('"capacity": 20','"capacity": 21') | Set-Content c.json
    '{"resources":{},"skipped":["delivery"]}' | Set-Content d.json
    $runs = foreach ($id in 'a','b','c','d') {
        $design = if ($id -eq 'a') { 'a.yaml' } else { 'b.yaml' }
        & $cli test $design --snapshot "$id.json" --evidence "$id.test.json" | Out-Host
        $expected = if ($id -eq 'b') { 0 } else { 1 }
        if ($LASTEXITCODE -ne $expected) { throw "test $id ($LASTEXITCODE)" }
        @{ design=$design; snapshot="$id.json"; evidence="$id.test.json" }
    }
    @{ runs=$runs } | ConvertTo-Json -Depth 4 | Set-Content runs.json
    & $cli compare-history runs.json --match-array-keys --format json --report review.html --markdown summary.md
    if ($LASTEXITCODE -ne 1) { throw "compare-history $LASTEXITCODE" }
    Get-Content summary.md
} finally {
    $PSNativeCommandUseErrorActionPreference = $previousPreference
    Pop-Location
}
$out.FullName
```

テストの終了コードは順番に 1、0、1、1。履歴の終了 1 は不一致や比較不能が残っているため。最後に表示したディレクトリの `review.html` で各区間を選び、`summary.md` と見比べる。

| 区間 | 明細で確認すること | 比較不能 |
| --- | --- | --- |
| 1 → 2 | 先頭だった経路の容量が添字0から1へ移り、解消1件 | 順序で検査した stages の2行 |
| 2 → 3 | 別の経路の容量が新規不一致1件 | 同じく2行 |
| 3 → 4 | 今回は対象を除外。前回の不一致を解消に含めない | 前回だけの6行と今回の SKIP で7行、論理 ID 1件 |

`--match-array-keys` を外し、出力ファイル名も変えて再実行すると、最初の区間は6行すべて比較不能になる。同じ経路での再発を試すには、最初からやり直して `c.json` の作成行を `Copy-Item a.json c.json` に変える。解消の次に同じ項目の新規不一致が出る。[実行一覧と出力の仕様](cli-reference.md#history)も参照。
