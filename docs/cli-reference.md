# CLI リファレンス

```text
infraspeckit validate <file> [--catalog <path> [--catalog-version <version>] [--strict]] [--format text|json]
infraspeckit render <file> --output <file.xlsx> [--format xlsx] [--catalog <path> [--catalog-version <version>] [--strict]] [--json]
```

診断の既定はテキスト。`validate --format json` と `render --json` は標準出力に[診断スキーマ](../schemas/diagnostics.schema.json)に従う JSON 文書を1個だけ書く。成功例は `{"valid":true,"diagnostics":[]}`。引数エラーは標準エラーに出し、検証結果を生成しない。ヘルプとバージョンは通常のテキスト出力。

| 終了コード | 意味 |
| --- | --- |
| 0 | 成功、ヘルプ、バージョン |
| 1 | YAML、設計、カタログ定義、版の選択、組織ルールまたは厳密検証の違反 |
| 2 | 引数、読み込み、出力、実行上のエラー。`--catalog` なしの `--strict` や `--catalog-version` を含む |

## Excel 出力

`render` は同じオプションの `validate` が成功する場合にのみ出力する。`--format` は帳票形式（現在は既定の xlsx のみ）。`--output` は新規のローカル .xlsx ファイルとする。親ディレクトリは必要に応じて作成し、同じディレクトリで書き込みを終えてから指定名に変更する。既存ファイルや[Excel のセル長上限](https://support.microsoft.com/en-us/excel/excel-specifications-and-limits)を超える入力は ISK003 となる。

| シート | 内容 |
| --- | --- |
| 設計概要 | 表紙とリソース一覧。対象環境、リソースグループ、用途、設定項目数を確認し、シート名から該当リソースへ移動できる |
| 種別ごとの設定表 | リソースごとに対象・用途・設計理由・関連要件 ID・備考をまとめ、その下に分類・設定項目・設計値を並べる。説明がある場合は「設定の意味」も表示する |
| API参照 | 論理 ID、API パス、表示名への変換前の値、型、リソース種別、API 版、カタログ版を絞り込める。論理 ID から設定表に戻れる |

リソースが1件のときは設定表、複数のときは設計概要を初期表示に指定する。プレビューアによっては常に先頭シートから開く。種別は完全な型名でグループ化し、[カタログの表示名](catalog-format.md#設定表の表示)がない場合や同じ型で表示名が異なる場合は、型名の最後の区切り以降をシート名に使う。禁止文字を置き換え、31文字以内に収め、名前の衝突には連番を付ける。

例えば4種類を各1件定義すると、設計概要、4枚の設定表、API参照の計6枚になる。同じ型を2件定義すると、1枚の設定表にリソースごとの表が YAML の記述順で縦に並ぶ。設計概要の「詳細シート」から各リソースの先頭に移動できる。

各リソース内では `display.order` の小さい順、同順位や未指定のものは YAML 順に出力する。日本語名がない場合は JSON Pointer、分類の既定は「一般」。設計値の原文は `expected` に記述し、分類・項目名・表示用の値・説明は[カタログの表示定義](catalog-format.md#設定表の表示)を同じ型・API 版のリソース間で共有する。

マップと配列は末端ごとに1行とする。未指定の項目は追加しない。空のマップ・配列と空文字列はそれぞれ `{}`、`[]`、`""` と表示する。型列で数値と文字列などを区別できる。設計値はすべて文字列セルに書き込み、式やリンクとして実行しない。編集した結果を YAML に戻す機能はない。

### 機密情報の扱い

カタログの有無にかかわらず、パスワード、トークン、秘密鍵、接続文字列などの典型的なキーや、一部の資格情報形式を検出して `[MASKED]` と表示する。マスク対象のマップ・配列は1行にまとめ、子の値を出さない。サブスクリプション ID は出力しない。

組織固有の項目は[カタログ](catalog-format.md)に `sensitive: true` を設定する。未指定のカタログや版が一致しない定義の保護は適用されない。自動検出には見落としや誤検出がある。ファイル名、識別子、キー名、自由記述欄も含め秘密の実値は入力せず、共有前に必ず確認する。

## 外部カタログを使う場合

カタログ未指定時は基本構造とリソース ID の一意性を検査し、成功時の JSON は従来どおり `{"valid":true,"diagnostics":[]}` となる。`expected` 内の値は検査しない。

`--catalog` で[カタログ](catalog-format.md)のファイルまたはディレクトリを指定する。`--catalog-version` はその中のカタログ版を固定する。API 版は常に設計 YAML に従う。部分検証（`partial`）では定義された型・許容値・必須項目・禁止値を検査する。`--strict`（`strict`）では API 未登録パス、未登録の型、API 版の不一致もエラーとする。

照合結果は設計の記述順で `catalogs` に示す。設計値の違反があっても照合結果を残す。構文エラーやカタログ選択の失敗などで照合できない場合は省略する。以下は `validate samples/widgets.yaml --catalog samples/catalogs --format json` の出力例。

```json
{
  "valid": true,
  "diagnostics": [],
  "catalogs": [
    {
      "path": "/resources/0",
      "status": "matched",
      "file": "widgets.catalog.yaml",
      "catalogVersion": "2026.12",
      "unregisteredPaths": ["/properties/featureEnabled"]
    }
  ],
  "catalogMode": "partial"
}
```

`matched` は型と版に一致する定義があることを示す。検証の成否は `valid` で判定する。`notFound`（型未登録）と `apiVersionMismatch`（API 版不一致）では file と catalogVersion が null になり、そのリソースの設計値と組織ルールは検査しない。

`unregisteredPaths` は各 `expected` からの JSON Pointer。値の末端（空のマップ・配列を含む）のうち、API 定義に一致するパスがないものを列挙する。定義済みパスの親コンテナは除く。値そのものは出力しない。

[実行手順](../README.md)・[診断コード](validation-rules.md)

catalog list/describe、init、lint、scaffold、coverage、inspect、paths、snapshot、test、diff、report は候補であり、現行 CLI では使用できない。
