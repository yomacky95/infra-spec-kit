# 外部リソースカタログ 1.0

設計 YAML が値の正本。任意のカタログはリソース型と API 版ごとに1ファイルで記述する。[JSON Schema](../schemas/catalog.schema.json) と [ADR 0005](adr/0005-external-catalogs.md) を参照。`validate` は定義を検査してから、対象の設計値に API 制約と組織ルールを適用する。

## 部分カタログの例

架空の型の `capacity` だけに型と許容値を定義する。パスは各リソースの `expected` を起点とする JSON Pointer。設計 YAML に実際の値を記述する。

```yaml
formatVersion: "1.0"
catalogVersion: "2026.12"
provider: azure
resourceType: Example.Provider/widgets
apiVersion: "2099-01-01"
properties:
  - path: /properties/capacity
    type: integer
    allowedValues: [0, 10, 20]
display:
  - path: /properties/capacity
    name:
      ja: 容量
      en: Capacity
    category: Sizing
    order: 10
policy:
  - path: /properties/capacity
    required: true
    forbiddenValues: [20]
```

| キー | 意味 |
| --- | --- |
| `formatVersion` | ファイル形式。文字列 `"1.0"` |
| `catalogVersion` | 定義の版。空白を含まない文字列。数値に見える版は引用する。CLI の版とは独立 |
| `provider`、`resourceType`、`apiVersion` | 1.0 では `target.provider`、1.1 では参照先の provider（azure または架空の example）と、各リソースの type、apiVersion を照合 |
| `properties` | GET 応答の部分定義を1件以上。各項目に `path` と JSON Schema の型名 `type` を指定。任意の `allowedValues` はその型に合う値の配列 |
| `display` | 任意。パス別に `name.ja` と `name.en` の一方または両方を指定。分類 `category` と順序 `order` は省略可 |
| `policy` | 任意。パス別に組織の必須指定 `required`、禁止値配列 `forbiddenValues`、保護対象 `sensitive` のうち1つ以上を指定 |

各セクション内で同じパスを2回指定するとエラー。別セクションで同じパスを記述できる。表示名や組織ルールだけを定義したパスは API の登録済み項目に含めない。パスは `/` で始め、キー内の `~` を `~0`、`/` を `~1` と書く。配列要素は 0 始まりの添字で指定する。ワイルドカード展開は行わない。

## 設定表の表示

任意の `resourceLabel` でリソース種別の表示名を付ける。`display` の `description` は設定項目の説明、`valueLabels` は特定の値に対する表示名と説明を指定する。以下は[サンプル](../samples/catalogs/storage.catalog.yaml)から抜き出した表示定義。

```yaml
resourceLabel: ストレージ アカウント
display:
  - path: /sku/name
    name: {ja: 性能と冗長性}
    category: 可用性
    order: 30
    description: 性能レベルとデータの複製方式
    valueLabels:
      - value: Standard_ZRS
        label: 標準・ゾーン冗長（ZRS）
        description: 同じリージョンの複数の可用性ゾーンに複製
```

`value` は文字列、数値、真偽値、null のいずれか。同じ項目で同じ値を重複登録できない。数値の 0、文字列の "0"、false を区別する。一致したときは `label` と、あれば値別の説明を使う。未定義の値は元の値と項目の説明を表示する。マスクされた値には値別のラベルや説明を適用しない。

表示定義は検証の範囲を変えない。Storage Account のサンプルでは表示が7項目、API の型制約は3項目。表示の参考資料は Microsoft の[アカウントの種類](https://learn.microsoft.com/ja-jp/azure/storage/common/storage-account-overview)、[冗長性](https://learn.microsoft.com/ja-jp/azure/storage/common/storage-redundancy)、[ネットワーク アクセス](https://learn.microsoft.com/ja-jp/azure/storage/common/storage-network-security-set-default-access)を参照。

## 出力時のマスキング

`properties` と `policy` に任意の真偽値 `sensitive` を指定できる。どちらかで true を指定すると、対応するパスとその配下を出力時にマスクする。false や省略で本体の保護や他方の true は解除できない。検証は元の値に対して行う。次の例は API 定義に含まれない組織固有の項目を追加で保護する。

```yaml
policy:
  - path: /properties/internalReference
    sensitive: true
```

[出力時の制限](cli-reference.md#機密情報の扱い)も参照。

## 読み込みと版の選択

1. [CLI](cli-reference.md) の `--catalog` で UTF-8 のファイルかディレクトリを指定する。ディレクトリでは直下の拡張子 .yaml と .yml を大文字小文字を区別せずに拾い、ファイル名の序数順で検査する。未指定時の探索や外部取得は行わない。
2. 全ファイルを[設計 YAML と同じ構文規則](specification-format.md)とカタログ専用スキーマで検査する。対象外の版も含め、破損や4項目（provider、型、API 版、カタログ版）の重複があれば失敗する。定義をマージしない。
3. 設計ごとに provider、型、API 版を大文字小文字も含めて完全一致で照合する。同じ組み合わせに複数版があれば `--catalog-version` が必要。明示した版が全体に存在しない場合や、該当する組み合わせが別のカタログ版にしかない場合は失敗する。
4. 該当版で型が未登録なら `notFound`、同じ型で別の API 版しかなければ `apiVersionMismatch` と示す。どちらも定義を流用せず、基本構造の検証は継続する。

## サンプルと出典

- [架空の設計](../samples/widgets.yaml)と[定義](../samples/catalogs/widgets.catalog.yaml)では、API 上の許容値に 20 を含め、組織ルールで 20 を禁止する。別の制約として保持する。
- [Storage Account](../samples/catalogs/storage.catalog.yaml) は [Microsoft の GET 仕様 2025-08-01](https://learn.microsoft.com/en-us/rest/api/storagerp/storage-accounts/get-properties?view=rest-storagerp-2025-08-01) の 200 応答と照合した。`properties` 配下の `publicNetworkAccess` の列挙値、`allowBlobPublicAccess` と `supportsHttpsTrafficOnly` の真偽型だけが対象。
- [異常例](../samples/invalid-catalog.yaml)は同じ API パスに異なる型を指定しており、ISK301 になる。

## 検証の範囲

基本構造とリソースの論理 ID 重複を常に検査する。以下のモードは `expected` 内の検証範囲を決める。

| 条件 | 登録済み項目 | 未登録項目・型 |
| --- | --- | --- |
| カタログ未指定 | 型別検査は行わない | 基本検証のみ |
| 部分検証（`--catalog`） | 宣言された型と許容値を検査 | API 定義の対象外として報告し、値を保持 |
| 厳密検証（`--catalog` と `--strict`） | 同じ制約を適用 | 必要な定義がなければエラー |
| 指定先の読み込み失敗、破損、重複、競合 | 診断して失敗 | カタログなしに切り替えない |

上の例では `capacity: 0` は有効、`capacity: "0"` は型違反、`capacity: 5` は許容値違反、`capacity: 20` は組織の禁止値に該当する。`featureEnabled: false` は部分検証では未登録、厳密検証では未知項目となる。

- 必須指定はパスの存在を検査する。`null`、`false`、数値の 0、空文字列はすべて存在する値であり、型と許容値は別に検査する。型名として null を指定するときは `type: "null"` と引用する。
- 組織ルールは API 定義の有無にかかわらず、一致したカタログ内で適用する。組織ルールだけでは API の登録済み項目にはならない。
- マップと配列はコンテナ全体と個々の子の制約を独立に検査する。子の定義がある親コンテナ（空の場合を含む）に型の宣言は不要。親の宣言だけでは配下の任意のキーを登録したことにはならない。
- 許容値と禁止値は[値の比較規則](specification-format.md#値の解釈と比較規則)に従う。許容値・禁止値の配列は `arrayMatching` の指定にかかわらず順番を含めて比較し、マップはキーの記述順を問わない。型変換や既定値による補完は行わない。

型が同じでも API 版が違えば定義を流用しない。部分定義では版の不一致と未検証範囲を示し、厳密検証では失敗とする。明示したカタログ版自体が見つからない場合は入力エラーとする。実測比較では未宣言の実測値を許容するため、設計側の厳密検証とは区別する。
