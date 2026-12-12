# ADR 0010 — 保存データと設計の比較

採用。2026-12-13

## 決定

論理 ID をキーにした JSON 応答を [test](../offline-test.md) で読む。取得・ファイル I/O は比較ロジックの外に置く。`ResourceComparison` は検証した設計と応答を JSON の型を保持したまま受け取り、型固有の登録なしで比較する。帳票の翻訳済み文字列は使わない。

比較対象は設計のキーに限定する。オブジェクトと配列を再帰的に処理し、スカラーに [JsonElement.DeepEquals](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonelement.deepequals?view=net-10.0) を使う。追加確認は応答本体に対して実行する。評価範囲を制限するため JSONPath の子選択に限定し、未対応式は ERROR とする。

[JsonPath.Net 2.2.0](https://www.nuget.org/packages/JsonPath.Net/2.2.0) は [MIT](https://github.com/json-everything/json-everything/blob/f53d4d27eeed6a73d377bf4188175f0b8a46f856/LICENSE) で、既存の Json.More.Net 2.2.0 で動作する。[ADR 0002](0002-validation.md) と同様、更新時は依存とライセンスの再確認が必要。

## 影響

明示的な除外に限り SKIP とし、応答が欠けた場合は ERROR とする。どちらも CI の成功にはしない。結果には設計側のパスと理由だけを残し、比較した値は含めない。通常の CI は匿名フィクスチャを使い、Azure 接続や実 ID を必要としない。
