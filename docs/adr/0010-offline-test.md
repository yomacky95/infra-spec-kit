# ADR 0010 — 保存データと設計の比較

採用。2026-12-13

## 決定

論理 ID をキーにした JSON 応答を [test](../offline-test.md) で読む。取得・ファイル I/O は比較ロジックの外に置く。`ResourceComparison` は検証した設計と応答を JSON の型を保持したまま受け取り、型固有の登録なしで比較する。帳票の翻訳済み文字列は使わない。

比較対象は設計のキーに限定する。オブジェクトと配列を再帰的に処理し、スカラーに [JsonElement.DeepEquals](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonelement.deepequals?view=net-10.0) を使う。追加確認は応答本体に対して実行する。評価範囲を制限するため JSONPath の子選択に限定し、未対応式は ERROR とする。

[JsonPath.Net 2.2.0](https://www.nuget.org/packages/JsonPath.Net/2.2.0) は [MIT](https://github.com/json-everything/json-everything/blob/f53d4d27eeed6a73d377bf4188175f0b8a46f856/LICENSE) で、既存の Json.More.Net 2.2.0 で動作する。[ADR 0002](0002-validation.md) と同様、更新時は依存とライセンスの再確認が必要。

### 2026-12-20 の更新判断

[#91](https://github.com/yomacky95/infra-spec-kit/issues/91) では [PR #73](https://github.com/yomacky95/infra-spec-kit/pull/73) を保留し、両パッケージの 2.2.0 を維持する。更新案の [JsonPath.Net 3.2.1](https://www.nuget.org/packages/JsonPath.Net/3.2.1) と、その依存先の [Json.More.Net 3.1.0](https://www.nuget.org/packages/Json.More.Net/3.1.0) は、いずれも nupkg の nuspec が `OSMFEULA.txt` を指定する。現行の MIT の告知をそのまま使えるとは判断できず、Tool と単体版それぞれの再配布条件を確認する必要がある。[更新案の CI](https://github.com/yomacky95/infra-spec-kit/actions/runs/50542612180/job/155953622735) もライセンス確認で停止した。

再検討時は直接参照を必要なプロジェクトに絞り、[依存更新手順](../../.agents/skills/update-nuget-notices/SKILL.md) に従って推移的依存を含む許諾と告知を確認する。JSONPath の受付範囲、欠落値・型・複数一致の判定、旧版との比較を再検証する。現行版に重大な問題が判明した場合は、修正版や代替の検証が済むまで公開を保留する。

## 影響

明示的な除外に限り SKIP とし、応答が欠けた場合は ERROR とする。どちらも CI の成功にはしない。結果には設計側のパスと理由だけを残し、比較した値は含めない。通常の CI は匿名フィクスチャを使い、Azure 接続や実 ID を必要としない。
