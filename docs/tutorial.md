# 初めての InfraSpecKit

[README](../README.md) の最初のテストが通ったら、販売管理システムを例に、設計の検証から不一致の調査までを試します。コマンドはリポジトリのルートで実行します。ソースが更新された場合は先に `dotnet build` を実行してください。すべて匿名サンプルで完結します。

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
dotnet run --project src/InfraSpecKit.Cli --no-build -- validate samples/targets.yaml --providers providers --format json
```

`valid` が true、`diagnostics` が空なら、構造と参照の検証に成功しています。環境変数形式のサブスクリプション ID は展開されません。管理対象が1つなら [1.0 の例](../samples/storage.yaml)も使えます。

## 2. 設計レビュー用の資料を作る

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- render samples/targets.yaml --catalog samples/catalogs --output reports/tutorial/parameters.xlsx
dotnet run --project src/InfraSpecKit.Cli --no-build -- render samples/targets.yaml --catalog samples/catalogs --format html --output reports/tutorial/design.html
dotnet run --project src/InfraSpecKit.Cli --no-build -- render samples/targets.yaml --catalog samples/catalogs --format test-spec --output reports/tutorial/spec.html
```

- Excel の「管理対象一覧」で対象を確認し、「リソース一覧」から同じ型の2つのストレージを見比べます。「API参照」で元のパスを確認できます。
- HTML 設計書の「要件対応表」から `SEC-001` をたどると、業務データと監査ログの該当箇所へ移動できます。
- テスト仕様書の `TAG-001` はまだ未実行です。次の手順で保存 JSON を照合します。

未登録パスが表示されたら、カタログがその設定の型や制約を定義しているか確認します。表示名が付いていても型が未定義の場合があります。

## 3. 不一致を再現する

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- test samples/targets.yaml --snapshot samples/offline/targets-drift.json --report reports/tutorial/review.html --evidence reports/tutorial/evidence.json
```

このコマンドは意図的に終了コード 1 を返します。PowerShell では直後に `$LASTEXITCODE`、bash では `echo $?` で確認できます。

```text
Result FAIL | PASS 6 FAIL 2 ERROR 0 SKIP 1
```

`review.html` の「要確認」を開き、[保存データ](../samples/offline/targets-drift.json)と設計を見比べてください。

| 対象 | 判定 | 調査のポイント |
| --- | --- | --- |
| `storage-app` の `/properties/allowBlobPublicAccess` | FAIL | 設計は false、保存データは true |
| `storage-app` の `TAG-001` | FAIL | タグに Owner がない |
| `network-monitor` | SKIP | 保存データの skipped に明示されている |
| `storage-logs` | PASS 3件 | 監査ログ側の3項目が設計と一致 |

実際の調査では、まずデータの対象と採取時点を確認します。不一致を解消するために設計値を無断で書き換えないでください。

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
dotnet run --project src/InfraSpecKit.Cli --no-build -- test samples/targets.yaml --snapshot reports/tutorial/confirmed.json --report reports/tutorial/confirmed.html
```

全9件が PASS になります。次に `10` を文字列の `"10"` に変え、別の出力名で実行してみてください。数値と文字列は別の型なので、`typeMismatch` になります。実際のエビデンスは編集せず、再取得したデータを使ってください。

## 5. 設計変更を比較する

[change-history.yaml](../samples/change-history.yaml) を旧版とみなし、監査ログだけの設計から3リソースに増えた場合を調べます。

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- diff samples/change-history.yaml samples/targets.yaml --report reports/tutorial/changes.html
dotnet run --project src/InfraSpecKit.Cli --no-build -- render samples/change-history.yaml --catalog samples/catalogs --output reports/tutorial/history.xlsx
```

差分8件のうち、`storage-logs` の `/sku` 削除は新版で検査対象から外れたことを示します。Excel の「変更履歴」は YAML の `changeHistory` に記入した経緯です。[設計差分と実測結果を同時に出力](review.md)することもできます。

## 6. 自分のリソースに応用する

架空の [widgets.yaml](../samples/widgets.yaml) と [表示・制約の例](../samples/catalogs/widgets.catalog.yaml) を開いてください。カタログを使わずに基本検証と保存データの照合ができます。組織のルールを加える場合は次の例を試します。

```sh
dotnet run --project src/InfraSpecKit.Cli --no-build -- validate samples/widgets.yaml --catalog samples/catalogs --format json
dotnet run --project src/InfraSpecKit.Cli --no-build -- validate samples/widgets-strict.yaml --catalog samples/catalogs --strict
dotnet run --project src/InfraSpecKit.Cli --no-build -- validate samples/invalid-policy.yaml --catalog samples/catalogs
```

最初の例は `featureEnabled` が未登録です。2番目はカタログに登録した項目だけなので厳密検証にも合格します。最後は API が許可する値を組織のポリシーが禁止しており、ISK405 で終了 1 になります。

## 困ったとき

| 現象 | 次に確認すること |
| --- | --- |
| ISK001 / ISK003 | 入力が UTF-8 のローカルファイルか、出力の拡張子と未使用のファイル名を確認 |
| ISK406 | 厳密検証で未登録のパスを確認し、必要なカタログ定義を追加 |
| `missingResource` | 設計と保存 JSON の論理 ID が大文字小文字まで一致しているかを確認 |
| `reportFailed` | 保存先と権限を確認し、新規ファイル名で再実行 |
| 終了 2 | [診断一覧](validation-rules.md) または [テスト理由コード](offline-test.md) を確認 |

実環境に進む場合は [Azure 実測手順](azure-test.md) で必要な権限と対象を確認してください。サンプルの架空リソースは実測用ではありません。
