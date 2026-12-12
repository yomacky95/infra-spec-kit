# CLI リファレンス

```text
infraspeckit validate <file> [--catalog <path> [--catalog-version <version>]] [--format text|json]
```

既定は text。json では標準出力に[診断スキーマ](../schemas/diagnostics.schema.json)に従う JSON 文書を1個だけ書く。成功例は `{"valid":true,"diagnostics":[]}`。引数エラーは標準エラーに出し、検証結果を生成しない。ヘルプとバージョンは通常のテキスト出力。

| 終了コード | 意味 |
| --- | --- |
| 0 | 成功、ヘルプ、バージョン |
| 1 | YAML、設計、カタログ定義または版の選択が不正 |
| 2 | 引数、読み込み、実行上のエラー |

## 外部カタログを使う場合

`--catalog` で[カタログ](catalog-format.md)のファイルまたはディレクトリを指定する。`--catalog-version` はその中のカタログ版を固定する。API 版は常に設計 YAML に従う。

成功時は設計の記述順で `catalogs` を追加する。以下は `validate samples/widgets.yaml --catalog samples/catalogs --format json` の出力を整形した例。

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
  ]
}
```

`matched` は型と版に一致する定義があることを示す。値の型・許容値・組織ルールはまだ検査しない。`notFound`（型未登録）と `apiVersionMismatch`（API 版不一致）では file と catalogVersion が null になる。これらの状態だけでは終了コードは 1 にならない。

`unregisteredPaths` は各 `expected` からの JSON Pointer。値の末端（空のマップ・配列を含む）のうち、API 定義に完全一致するパスがないものを列挙する。値そのものは出力しない。

[実行手順](../README.md)・[診断コード](validation-rules.md)

次は任意の外部カタログによる追加検証、続いてカタログなしでも使える render を予定している。catalog list/describe、init、lint、scaffold、coverage、inspect、paths、snapshot、test、diff、report は候補であり、現行 CLI では使用できない。
