# 外部リソースカタログの設計案

M2 で実装予定。現在の `validate` はカタログを読み込まない。[ADR 0005](adr/0005-external-catalogs.md) が設計上の決定を示す。以下のキー名は [#4](https://github.com/yomacky95/infra-spec-kit/issues/4) で JSON Schema とともに確定する。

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
```

| 情報 | 所有する定義 |
| --- | --- |
| GET のパス、型、許容値、機密区分、取得方法 | API 定義。作成・更新仕様と分離する |
| 必須設計項目、禁止値、追加の機密区分 | 任意の組織ポリシー。API の制約や保護を弱めない |
| 名称、説明、分類、順序、表示値 | 表示情報。未翻訳時にはパスを表示する |

## 検証の範囲

基本構造の検査は常に行う。以下の違いは `expected` 内に適用される。

| 条件 | 登録済み項目 | 未登録項目・型 |
| --- | --- | --- |
| カタログ未指定 | 型別検査は行わない | 基本検証、帳票、汎用比較を継続 |
| 部分定義 | 宣言された型と許容値を検査 | 未検証と明示し、値を保持。未登録だけを理由に失敗させない |
| 明示的な厳密検証 | 同じ制約を適用 | 検証範囲に必要な定義がなければエラー |
| 指定先の読み込み失敗、破損、重複、競合 | 診断して失敗 | カタログなしに切り替えない |

上の例では `capacity: 0` は有効、`capacity: "0"` は型違反、`capacity: 5` は許容値違反となる。`featureEnabled: false` は部分定義では未検証、厳密検証では未知項目となる。パスの親である `properties` を未知項目と誤判定しない。項目が欠落した場合は、必須の指定があるときだけ不足を報告する。

型が同じでも API 版が違えば定義を流用しない。部分定義では版の不一致と未検証範囲を示し、厳密検証では失敗とする。明示したカタログ版自体が見つからない場合は入力エラーとする。実測比較では未宣言の実測値を許容するため、設計側の厳密検証とは区別する。
