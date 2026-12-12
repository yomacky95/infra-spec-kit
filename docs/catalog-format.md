# 外部リソースカタログ 1.0

設計 YAML が値の正本。任意のカタログはリソース型と API 版ごとに1ファイルで記述する。[JSON Schema](../schemas/catalog.schema.json) と [ADR 0005](adr/0005-external-catalogs.md) を参照。現行の `validate` はカタログ自体を検査し、設計に対応する定義と未登録パスを示す。設計値への制約と組織ポリシーの適用は [#5](https://github.com/yomacky95/infra-spec-kit/issues/5) で追加予定。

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
| `provider`、`resourceType`、`apiVersion` | 設計の `target.provider`（現在は azure）、`resources[].type`、`resources[].apiVersion` と照合 |
| `properties` | GET 応答の部分定義を1件以上。各項目に `path` と JSON Schema の型名 `type` を指定。任意の `allowedValues` はその型に合う値の配列 |
| `display` | 任意。パス別に `name.ja` と `name.en` の一方または両方を指定。分類 `category` と順序 `order` は省略可 |
| `policy` | 任意。パス別に組織の必須指定 `required` と禁止値配列 `forbiddenValues` の一方または両方を指定 |

各セクション内で同じパスを2回指定するとエラー。別セクションで同じパスを記述できる。表示名や組織ルールだけを定義したパスは API の登録済み項目に含めない。パスは `/` で始め、キー内の `~` を `~0`、`/` を `~1` と書く。配列要素は 0 始まりの添字で指定する。ワイルドカード展開は行わない。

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

基本構造の検査は常に行う。以下は #5 で予定している `expected` 内の検証規則。

| 条件 | 登録済み項目 | 未登録項目・型 |
| --- | --- | --- |
| カタログ未指定 | 型別検査は行わない | 基本検証、帳票、汎用比較を継続 |
| 部分定義 | 宣言された型と許容値を検査 | 未検証と明示し、値を保持。未登録だけを理由に失敗させない |
| 明示的な厳密検証 | 同じ制約を適用 | 検証範囲に必要な定義がなければエラー |
| 指定先の読み込み失敗、破損、重複、競合 | 診断して失敗 | カタログなしに切り替えない |

上の例では `capacity: 0` は有効、`capacity: "0"` は型違反、`capacity: 5` は許容値違反となる。`featureEnabled: false` は部分定義では未検証、厳密検証では未知項目となる。パスの親である `properties` を未知項目と誤判定しない。項目が欠落した場合は、必須の指定があるときだけ不足を報告する。

型が同じでも API 版が違えば定義を流用しない。部分定義では版の不一致と未検証範囲を示し、厳密検証では失敗とする。明示したカタログ版自体が見つからない場合は入力エラーとする。実測比較では未宣言の実測値を許容するため、設計側の厳密検証とは区別する。
