# 仕様 1.0 / 1.1（草案）

[入力スキーマ](../schemas/specification.schema.json)と[正常例](../samples/storage.yaml)が構造の基準。UTF-8 の単一 YAML 文書。キーは大文字小文字を区別する文字列。重複、非文字列キー、明示タグ、アンカー、エイリアス、マージキー、深さ 64 を超える入れ子を拒否する。環境変数形式の記述は文字列のまま保持する。

| 場所 | 必須 | 任意 |
| --- | --- | --- |
| ルート | version（文字列 "1.0" または "1.1"）、metadata、resources（1件以上）、版に応じた管理対象 | changeHistory |
| metadata | project、environment | description |
| 1.0 の target | provider（azure）、subscriptionId、resourceGroup | — |
| 1.1 の targets（1件以上）の各要素 | id、name、provider、scope | — |
| 各 resource | id、name、type、apiVersion、expected（空でないマップ）、1.1 では target | design、assertions |
| design | purpose | rationale、requirements（要件 ID の配列）、notes（リソース全体の備考） |
| assertions の各要素 | id、path、operator（exists） | description |

文字列項目は空白だけの値を認めない。assertions は指定時に1件以上。path は $ で始まる式とし、[test](offline-test.md) で構文解析と評価を行う。expected の外では列挙外のキーを拒否する。

各リソースの id は同じ設計文書内で一意とする。リソース型にかかわらず大文字小文字を区別して照合する。type には任意のリソース型を指定でき、expected には GET 応答に対応する空でない JSON オブジェクトを記述する。構造検証の成功だけでは API 版やプロパティ名の実在性を保証しない。[外部カタログ](catalog-format.md)を指定した範囲で追加検証する。

## 設計の変更履歴

両版でルートに [changeHistory](../samples/change-history.yaml) 配列を追加できる。1要素は設計書の1回の変更を表す。記録は任意で、リソースの検査やカタログの照合には影響しない。

| キー | 内容 |
| --- | --- |
| date | 必須。実在する日付を YYYY-MM-DD で記述 |
| summary | 必須。変更内容を短く記述 |
| revision | 任意。設計書の版を32文字以内の1行で記述。数値に見える版は `"1.0"` のように引用 |
| author | 任意。担当チーム名などを64文字以内の1行で記述 |
| details | 任意。変更理由、対象、影響範囲などを記述。改行を保持するには YAML の `|-` を使用 |

すべて文字列。設計書の版とルートのフォーマット版 `version` は独立している。日付が同じ場合は記述順を維持する。履歴にも秘密の実値を記載しない。

## 管理対象

1.0 はルートの `target` を全リソースで共有する。1.1 はルートの `targets` 配列に名前付きの管理対象を置く。各 `resources[].target` は、同じ文書内の一意な `targets[].id` を大文字小文字まで一致させて参照する。対象が1件でも参照は必須。両形式は混在できない。対象の ID とリソースの論理 ID は別々に管理する。

| provider | scope の必須文字列 | 任意の文字列 |
| --- | --- | --- |
| azure | subscriptionId | subscriptionName、resourceGroup |
| example（架空） | accountId | accountName、region |

Azure で `resourceGroup` を省くとサブスクリプション単位の対象になる。グループが複数あれば同じサブスクリプションを参照する管理対象を分ける。ID の実在性、各リソース型がその管理範囲に属せるかは検査しない。サブスクリプションやグループ自体の設定を検査したい場合は、独立したリソースとして `expected` を定義する。

移行するには版を "1.1" とし、従来の provider は管理対象の直下に、subscriptionId と resourceGroup は scope に移す。管理対象に id と name を付け、各リソースに target を加える。[Azure の例](../samples/targets.yaml)と[異なるプロバイダーを含む例](../samples/mixed-targets.yaml)を参照。

## 値の解釈と比較規則

- 引用符付きとブロックスカラーは文字列。プレーンな true / false、null（各小文字・先頭大文字・全大文字）、~、値省略をそれぞれ真偽値・null とする。JSON 数値文法の値は数値。その他のプレーンな値（yes、日付、先頭ゼロ付き整数など）は文字列。
- 比較では未宣言の実測プロパティを無視する。宣言済みキーの欠落は null 指定でも不一致。null、false、0、空文字列は別値。文字列は序数比較、数値は数学的な値で比較し、文字列から変換しない。
- マップはキー順を無視し再帰的に比較する。配列は長さと順序を含め要素ごとに比較し、空配列は空配列にだけ一致する。
