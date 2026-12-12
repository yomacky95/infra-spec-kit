# アーキテクチャ

```text
CLI (ファイル、引数、出力、終了コード)
  └─ Core
       YAML イベント → JSON 値と位置索引 → 埋め込み Schema → 診断
Tests → CLI / Core + samples + 診断 Schema
```

CLI は UTF-8 を読み、Core にテキストとファイル名を渡す。Core は環境変数やネットワークを参照しない。位置索引のキーは JSON Pointer。構文が壊れている場合は後続の検証を実行しない。CLI が結果をテキストまたは JSON に変換する。スキーマはビルド時に同梱し、カレントディレクトリに依存させない。

## 拡張の境界（M2 以降）

```text
設計 YAML → 基本構造検証 → 型・値を保持した仕様 ─┬→ 帳票生成
                           ↑                     └→ 汎用比較 → 結果 → 報告書
           任意の制約・組織ポリシー                     ↑
                                             保存 JSON または ARM GET
```

設計 YAML だけで基本検証、帳票生成、汎用比較に必要な期待値を得る。比較には別途、実測データが必要となる。外部の API 定義と組織ポリシーは検査を追加し、表示情報は出力に使う。表示名の欠落時はパスに戻す。どの定義も設計値を変更しない。

取得層は匿名化した保存データと ARM GET を扱う。取得失敗は ERROR とし、秘密は収集しない。カタログなしでも出力前に機密情報を保護し、組織側で保護対象を追加できるようにする。

## 設計判断

- [0001 CLI と Core](adr/0001-scope.md) · [0002 YAML と JSON Schema](adr/0002-validation.md) · [0003 ライセンス](adr/0003-license.md)
- [0004 汎用エンジン](adr/0004-resource-agnostic-engine.md) · [0005 外部カタログ](adr/0005-external-catalogs.md) · [0006 CLI 配布](adr/0006-cli-distribution.md)
