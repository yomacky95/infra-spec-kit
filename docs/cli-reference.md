# CLI リファレンス

```text
infraspeckit validate <file> [--catalog <path> [--catalog-version <version>] [--strict]] [--format text|json]
```

既定は text。json では標準出力に[診断スキーマ](../schemas/diagnostics.schema.json)に従う JSON 文書を1個だけ書く。成功例は `{"valid":true,"diagnostics":[]}`。引数エラーは標準エラーに出し、検証結果を生成しない。ヘルプとバージョンは通常のテキスト出力。

| 終了コード | 意味 |
| --- | --- |
| 0 | 成功、ヘルプ、バージョン |
| 1 | YAML、設計、カタログ定義、版の選択、組織ルールまたは厳密検証の違反 |
| 2 | 引数、読み込み、実行上のエラー。`--catalog` なしの `--strict` や `--catalog-version` を含む |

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

次はカタログなしでも使える render を予定している。catalog list/describe、init、lint、scaffold、coverage、inspect、paths、snapshot、test、diff、report は候補であり、現行 CLI では使用できない。
