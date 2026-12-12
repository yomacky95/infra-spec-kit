# オフライン構成テスト

```sh
infraspeckit test samples/storage.yaml --snapshot samples/offline/storage.json
infraspeckit test samples/widgets.yaml --snapshot samples/offline/widgets.json --format json
infraspeckit test samples/targets.yaml --snapshot samples/offline/targets-drift.json
```

最後の例は差異を再現するため、終了コード 1 になる。設計 1.0・1.1 の基本検証を行い、カタログや認証情報は使わない。組織ポリシーも確認する場合は事前に `validate --catalog` を実行する。

## 入力

[スナップショットのスキーマ](../schemas/snapshot.schema.json)に従う UTF-8 JSON を用意する。次は [targets.yaml](../samples/targets.yaml) の一部だけを検査する例。

```json
{
  "resources": {
    "network-monitor": { "properties": { "capacity": 10 } }
  },
  "skipped": ["storage-app", "storage-logs"]
}
```

- `resources` のキーは YAML の論理 ID。大文字小文字まで一致させ、値には応答オブジェクトを格納する。名前や配列順は対応付けに使わない。
- 意図的に検査しない ID だけを `skipped` に列挙する。取得失敗をここに入れない。両方にないリソースは ERROR。未知の ID、重複キー、両方への指定、除外の重複、未知のトップレベル項目は入力エラー。
- JSON の深さは全体で64階層まで。コメント・末尾カンマ・不正な Unicode は許容しない。実際の応答は匿名化し、Git 管理外の `snapshots/` などで扱う。

## 比較規則

YAML のリソース順に `expected` 内のキーだけをたどり、続いて `assertions` を記述順に評価する。各応答をルートにする。

- 通常のパスは JSON Pointer。マップの順序や未宣言キーは無視する。`{}` はオブジェクトの存在を求める。欠落と null、false、0、空文字列を区別する。文字列は序数で比較し、数値は丸めや文字列変換を行わずに比較する。
- 配列は長さと順序を検査する。長さが違うときは配列自体に FAIL を記録し、両方に存在する要素は添字順に比較する。空配列は空配列だけに一致する。
- 項目の欠落や親の型違いがあれば、そのパスで1件を記録し、子への比較を打ち切る。集計は記録した判定数で、HTML テスト仕様書の行数と異なる場合がある。
- 追加確認 `operator: exists` は JSONPath が1件以上のノードを選択すれば PASS。値が null でも存在する。`$`、子の名前、単一の配列添字、ワイルドカードを組み合わせられる。例は `$.tags.Owner`、`$['a.b']`、`$.items[0].name`、`$.items[*].name`。再帰、フィルター、複数選択、スライス、1024 UTF-16 コード単位または64段を超える式には対応しない。無効・未対応の式は ERROR。

## 結果

総合判定は上から順に優先する。仮に除外だけでも成功にならない。

| 判定 | 終了コード | 意味 |
| --- | --- | --- |
| ERROR | 2 | 入力・取得データ・評価に問題がある |
| FAIL | 1 | 設計との不一致、存在確認で該当なし |
| SKIP | 1 | 明示的な除外があり検査が未完了 |
| PASS | 0 | 全件合格 |

引数エラーは終了コード 2 で標準エラーに使用法を表示する。`--format json` は[結果スキーマ](../schemas/test-result.schema.json)に沿い、総合判定 `status`、件数 `summary`、判定一覧 `checks` を返す。判定には論理 ID、パス、追加確認 ID、状態、理由がある。リソース全体のエラー・除外や評価できない式は空のパスを返す。入力全体のエラーは論理 ID が null になる。

| 理由 | 確認すること |
| --- | --- |
| match / exists | 一致、または追加確認で対象が存在 |
| missingProperty / typeMismatch / valueMismatch / lengthMismatch | キーの有無、型、値、配列長 |
| notFound | 有効な JSONPath に該当するノードがない |
| excluded | 意図した除外かどうか |
| missingResource / invalidResource | 応答が欠けている、またはオブジェクトでない |
| invalidOrUnsupportedPath / evaluationFailed | 式の構文、対応範囲、評価時の問題 |
| invalidDesign / invalidSnapshot | `validate` の診断、または保存データの形式と論理 ID |
| inputReadFailed / comparisonFailed | ファイルの場所・文字コード、または処理中の予期しない失敗 |

期待値、実測値、例外本文は出力しない。機密キー配下では子のパスを伏せる。設計上の識別子やパスにも秘密を含めない。実環境との通信や取得の成否の推測は行わない。必要に応じて [HTML 報告書とエビデンス JSON](review.md) を同時に生成できる。
