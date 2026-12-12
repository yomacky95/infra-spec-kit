# CLI リファレンス

```text
infraspeckit validate <file> [--format text|json]
```

既定は text。json では標準出力に[診断スキーマ](../schemas/diagnostics.schema.json)に従う JSON 文書を1個だけ書く。成功例は `{"valid":true,"diagnostics":[]}`。引数エラーは標準エラーに出し、検証結果を生成しない。ヘルプとバージョンは通常のテキスト出力。

| 終了コード | 意味 |
| --- | --- |
| 0 | 成功、ヘルプ、バージョン |
| 1 | YAML または仕様が不正 |
| 2 | 引数、読み込み、実行上のエラー |

[実行手順](../README.md)・[診断コード](validation-rules.md)

次は任意の外部カタログによる追加検証、続いてカタログなしでも使える render を予定している。catalog list/describe、init、lint、scaffold、coverage、inspect、paths、snapshot、test、diff、report は候補であり、現行 CLI では使用できない。
