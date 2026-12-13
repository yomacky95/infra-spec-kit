# Azure の設計レビューと実測

## ARM テンプレートの必須項目を確認する

これはエージェントが行う設計レビュー。CLI の `validate` は ARM テンプレートを取得しない。実環境へのログインは不要。Azure 以外の管理対象には適用しない。

1. リソースごとに管理対象の provider、完全な型、API バージョンを確認する。版が未指定ならプロジェクトの IaC や設計標準を確認する。決まっていなければ公式資料で確認できた候補を根拠とともに明示して下書きを作り、確定前に確認する。指定された版は置き換えない。
2. [Microsoft Learn のリソースリファレンス](https://learn.microsoft.com/en-us/azure/templates/)で該当の型と版を開く。ARM template JSON の表と、参照先の入れ子の型の表を読む。URL とページ見出しの型・版が一致することを確認する。検索には公開された型と版だけを使い、社内名や設計値を送らない。
3. 必須と明記された項目、選択した構成でのみ必須の項目、指定済みのプロパティの型・列挙値を確認する。任意の親を省略したときは、その子を常に必須と扱わない。配列要素や入れ子も対象にする。サンプルに出ているだけの値を必須扱いしない。
4. ARM のリソース直下の `type`、`apiVersion`、`name` は YAML のリソース直下と照合する。`location`、`sku.name`、`properties.*` などは `expected` 内と照合する。実際の YAML パスを示す。未定・仮置きは未確定。欠落、null、型違反、許容値違反を区別し、false や 0 を欠落扱いしない。
5. 同じ API 版の公式 [Azure REST API リファレンス](https://learn.microsoft.com/en-us/rest/api/azure/)で GET 応答のパスと型を別途確認する。作成時だけの入力、読み取り専用項目、取得時に表現が変わる値を区別する。作成に必要でもテスト範囲外の項目は IaC 側の確認事項に残す。秘密や書き込み専用の値を YAML に追加しない。
6. 利用者に型・版、参照した公式 URL、YAML パス、充足・不足・条件付き・未確認の別と対処を短く報告する。例として「未指定の必須項目を追加しますか？」ではなく、選択が必要な設定名と理由を示す。資料にアクセスできない場合や版が一致しない場合は未確認とし、資料の提供や版の確認を依頼する。下書きとローカル検証は可能な範囲で進める。全項目の検証済みとは言わない。

例として [Storage Account 2025-08-01 の ARM 定義](https://learn.microsoft.com/en-us/azure/templates/microsoft.storage/2025-08-01/storageaccounts)では、リソース名、種類（`kind`）、リージョン、SKU とその名前の必須指定を確認する。`expected.kind` がなければ不足を報告し、`StorageV2` を勝手に補わない。[同版の GET](https://learn.microsoft.com/en-us/rest/api/storagerp/storage-accounts/get-properties?view=rest-storagerp-2025-08-01)で取得可能な項目も調べる。Blob の匿名アクセスとネットワーク制限は別の要件。追加の検討事項は必須違反と分ける。

## 実環境のテストを明示的に依頼された場合

対象は Azure パブリッククラウドのリソースグループ直下のリソースのみ。読み取り権限と Azure CLI のログイン状態を確認する。GET が秘密を返さず、対象に機密設定や機密タグがないと確認できない場合は接続を避け、匿名化済みの保存 JSON を依頼する。

利用者が指定したローカルの対応ファイルには `resources` オブジェクトの各論理 ID に `resourceId`（完全な ARM ID）と `apiVersion` を設定する。全対象の名前、所属、型、版が設計と一致することを確認する。実 ID をチャットに貼らせない。対応ファイルや実測結果は Git 管理外に置く。

```sh
infraspeckit test design.local.yaml --azure azure.local.json --format json --report reports/azure.html --evidence reports/azure.json
```

指定先への読み取り専用 GET に限定する。自動探索、変更、鍵の取得、応答本文の保存、無断の再試行をしない。取得失敗は ERROR として報告する。
