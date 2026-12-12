# 仕様 1.0（草案）

[入力スキーマ](../schemas/specification.schema.json)と[正常例](../samples/storage.yaml)が構造の基準。UTF-8 の単一 YAML 文書。キーは大文字小文字を区別する文字列。重複、非文字列キー、明示タグ、アンカー、エイリアス、マージキー、深さ 64 を超える入れ子を拒否する。環境変数形式の記述は文字列のまま保持する。

| 場所 | 必須 | 任意 |
| --- | --- | --- |
| ルート | version（文字列 "1.0"）、metadata、target、resources（1件以上） | — |
| metadata | project、environment | description |
| target | provider（azure）、subscriptionId、resourceGroup | — |
| 各 resource | id、name、type、apiVersion、expected（空でないマップ） | design、assertions |
| design | purpose | rationale、requirements（要件 ID の配列）、notes（リソース全体の備考） |
| assertions の各要素 | id、path、operator（exists） | description |

文字列項目は空白だけの値を認めない。assertions は指定時に1件以上。path は $ で始まる式とし、構文解析と評価は後続。expected の外では列挙外のキーを拒否する。

各リソースの id は同じ設計文書内で一意とする。リソース型にかかわらず大文字小文字を区別して照合する。type には任意のリソース型を指定でき、expected には GET 応答に対応する空でない JSON オブジェクトを記述する。構造検証の成功だけでは API 版やプロパティ名の実在性を保証しない。[外部カタログ](catalog-format.md)を指定した範囲で追加検証する。

## 値の解釈と将来の比較規則

- 引用符付きとブロックスカラーは文字列。プレーンな true / false、null（各小文字・先頭大文字・全大文字）、~、値省略をそれぞれ真偽値・null とする。JSON 数値文法の値は数値。その他のプレーンな値（yes、日付、先頭ゼロ付き整数など）は文字列。
- 比較では未宣言の実測プロパティを無視する。宣言済みキーの欠落は null 指定でも不一致。null、false、0、空文字列は別値。文字列は序数比較、数値は数学的な値で比較し、文字列から変換しない。
- マップはキー順を無視し再帰的に比較する。配列は長さと順序を含め要素ごとに比較し、空配列は空配列にだけ一致する。
