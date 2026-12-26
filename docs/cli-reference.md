# CLI リファレンス

[CLI 1.0 の互換性](compatibility.md)に、各操作の既定値、終了コード、出力の読み分けと検証例をまとめています。

[`catalog plan`](#表示カタログの編集箇所を確認する) は 1.1.0 から使えます。1.0.0 では `catalog coverage` で表示名の不足を確認できます。

```text
infraspeckit init [--output <directory>]
infraspeckit skill install [--agent codex|claude|copilot] [--output <project>]
infraspeckit catalog scaffold <file> --output <directory>
infraspeckit catalog coverage <file> --catalog <path> [--catalog-version <version>] [--format text|json]
infraspeckit catalog plan <file> --catalog <path> [--catalog-version <version>] [--format text|json]
infraspeckit validate <file> [--catalog <path> [--catalog-version <version>] [--strict]] [--providers <path>] [--format text|json]
infraspeckit preflight <file> [--snapshot <file.json> | --azure <bindings.local.json>] [--format text|json]
infraspeckit render <file> --output <file> [--format xlsx|html|test-spec] [--catalog <path> [--catalog-version <version>] [--strict]] [--providers <path>] [--include-scope-ids] [--json] [--baseline <before.yaml>]
infraspeckit test <file> (--snapshot <file.json> | --azure <bindings.local.json>) [--format text|json] [--baseline <before.yaml>] [--report <file.html> [--catalog <path> [--catalog-version <version>]]] [--evidence <file.json>]
infraspeckit diff <before.yaml> <after.yaml> [--report <file.html>] [--evidence <file.json>] [--markdown <file.md>]
infraspeckit compare-results <before.json> <after.json> --design <file.yaml> [--previous-design <file.yaml>] [--before-bindings <file.json> --after-bindings <file.json> | --before-snapshot <file.json> --after-snapshot <file.json>] [--match-array-keys] [--format text|json] [--report <file.html> [--catalog <path> [--catalog-version <version>]]] [--markdown <file.md>]
infraspeckit compare-history <runs.json> [--match-array-keys] [--format text|json] [--report <file.html>] [--markdown <file.md>]
```

診断の既定はテキスト。`validate --format json` と `render --json` は標準出力に[診断スキーマ](../schemas/diagnostics.schema.json)に従う JSON 文書を1個だけ書く。成功例は `{"valid":true,"diagnostics":[]}`。引数エラーは標準エラーに出し、検証結果を生成しない。ヘルプとバージョンは通常のテキスト出力。

| 終了コード | validate と render の意味 |
| --- | --- |
| 0 | 成功、ヘルプ、バージョン |
| 1 | YAML、設計、カタログ定義、版の選択、組織ルールまたは厳密検証の違反 |
| 2 | 引数、読み込み、出力、実行上のエラー。`--catalog` なしの `--strict` や `--catalog-version` を含む |

1.8.0 で追加した実行履歴や配列の照合は[実行一覧と比較出力](#history)、1.9.0 で追加した `render --baseline` と `diff --markdown` は[設計変更の確認](#design-review)を参照。

## プロジェクトに Skill を導入する

0.3.1 で追加。ソースから試す場合はリポジトリのルートで次のコマンドを実行し、対象プロジェクトを指定する。

```sh
dotnet run --project src/InfraSpecKit.Cli -- skill install --output ../my-project
```

導入機能のある CLI を使う場合、対象プロジェクト内で `infraspeckit skill install` を実行する。対話端末では番号かエージェント名を入力する。標準入力がリダイレクトされている場合は `--agent` が必要。`--output` はプロジェクトのルートで、既定は現在のフォルダー。

| 選択 | 導入先 | 明示的に呼ぶ例 |
| --- | --- | --- |
| 1 / `--agent codex` | `.agents/skills/use-infraspeckit/` | [Codex CLI・IDE](https://learn.chatgpt.com/docs/build-skills) で `$use-infraspeckit` |
| 2 / `--agent claude` | `.claude/skills/use-infraspeckit/` | [Claude Code](https://code.claude.com/docs/en/skills) で `/use-infraspeckit` |
| 3 / `--agent copilot` | `.github/skills/use-infraspeckit/` | [GitHub Copilot（VS Code）](https://code.visualstudio.com/docs/agent-customization/agent-skills) で `/use-infraspeckit` |

導入はローカルのみ。選んだ場所に SKILL.md、ARM 確認手順、設計スキーマ、ストレージの設計例・カタログ・保存 JSON を展開する。Codex には `agents/openai.yaml` も付く。[Copilot は他の2か所も探索する](https://docs.github.com/en/copilot/concepts/customizations/agent-skills)ため、すでに同じ Skill が見えている場合は追加導入不要。CLI 本体やエージェントの設定は変更しない。

成功は終了 0。引数不正、既存の同名フォルダー、書き込み失敗は終了 2。上書きや削除はしない。更新内容を比べるには別の空きフォルダーに導入する。

プロジェクトを開き直し、「東日本に Standard ZRS のストレージを1つ。パラシ作って」「同じ内容を HTML で作って」「この YAML と保存 JSON でインフラ単体テストして」と依頼できる。自動選択されない場合は上記の名前で呼ぶ。出力には別途 CLI の実行環境が必要で、既存の単体版や .NET Tool、.NET 10 SDK の `dnx` を利用できる。

Azure の新規設計・変更・レビューではエージェントが [公式 ARM 定義](https://learn.microsoft.com/en-us/azure/templates/)と同じ版の GET 仕様を確認する。作成時の必須項目とテスト対象を分け、条件付き必須・不足・未確認を根拠とともに返す。公式資料を参照できない場合は未確認とする。非 Azure の設計は対象外。CLI の `validate` の検証範囲は変わらない。Azure の実測は[対象を明示した依頼](azure-test.md)がある場合に限る。

## 初期ファイルの生成

`infraspeckit init` は空のカレントディレクトリに、`infraspeckit init --output demo` は新規または空のローカルディレクトリに、[設計例](../samples/starter.yaml)を `design.yaml`、[保存データ](../samples/offline/starter.json)を `snapshot.json` として書き出す。0.2.0 で追加。

両ファイルは CLI に同梱し、クラウド接続やカタログを使わない。成功時は終了 0 で、出力先の中で実行する検証・HTML 作成・比較の手順を表示する。ファイルやサブディレクトリのある出力先、URL・UNC 形式のパス、書き込み失敗、引数エラーは標準エラーに診断を出し、終了 2 とする。上書きオプションはない。

## 表示カタログのひな形を生成する

0.3.0 で追加した `catalog scaffold` は、ローカルの設計 YAML 1.0 / 1.1 を検証し、[カタログ形式 1.1](catalog-format.md#表示名だけで始める) のファイルを生成する。以下は[サンプルの準備](tutorial.md#準備)を済ませたフォルダーで実行する。

```sh
infraspeckit catalog scaffold samples/starter.yaml --output reports/catalogs
```

`reports/catalogs/001-widgets.catalog.yaml` を開き、`path` はそのままで、`name.ja` を読みやすい名前に置き換える。初期値は元のパスと同じなので、未編集の項目は帳票の表示が変わらない。

```yaml
  - path: "/properties/capacity"
    name: {ja: "同時に受け付ける注文数"}
```

```sh
infraspeckit validate samples/starter.yaml --catalog reports/catalogs --format json
infraspeckit render samples/starter.yaml --catalog reports/catalogs --output reports/orders-labeled.xlsx
```

- `--output` は必須。新規または空のローカルディレクトリを指定する。再生成する場合は別の場所に出力し、編集済みの定義と比較する。既存カタログの自動更新や結合は行わない。
- provider、型、API 版の順に文字列の序数順で並べ、組み合わせごとに1ファイルを作る。ファイル名は連番と型末尾の英数字から作る。連番は入力により変わるため、対応はファイル内の3項目で確認する。`catalogVersion` は初期値 `draft` から利用者が管理する版に変更できる。
- 同じ組み合わせでは設計で最初に登場する順にパスをまとめる。空のマップ・配列や null も対象。配列は設計上の添字を使い、`arrayMatching` のキー値は使わない。キーの `~` と `/` は `~0` と `~1` に変換する。
- 設計値、リソース名・ID、管理対象の ID、説明、検査条件は転記しない。自動保護された項目は親のパスまでにとどめる。既存カタログの組織固有の保護指定は読み込まない。型、API 版、マップのキーは出力されるので、識別子や機密情報をキーに含めない。共有前に必ず内容を確認する。
- 型制約や組織ルールは推定しない。生成直後は全項目が API 未登録となる。`--strict` の結果は表示名を編集しても変わらない。

成功は終了 0。設計の検証失敗やカタログに変換できない入力（空白の入った型、マスクされたパスなど）は終了 1。引数の誤り、入出力や実行上の失敗は終了 2。エラーは標準エラーに表示する。

## 表示名の不足を確認する

0.3.0 で追加した `catalog coverage` は、設計 YAML と明示したカタログを読み、Excel・HTML 帳票で日本語名が付かない設定パスを列挙する。ファイルの作成や更新、クラウド接続は行わない。

上の手順で注文数だけを編集した場合は、同じディレクトリを指定する。

```sh
infraspeckit catalog coverage samples/starter.yaml --catalog reports/catalogs
```

```text
example | Example.Provider/widgets | API 2099-01-01 | matched draft | missing 1/2
  /properties/publicAccess
Display names: incomplete
```

`missing 1/2` は2項目のうち1項目に表示名が必要という意味。対象パスの `name.ja` を「外部からのアクセス」に変えて再実行すると `complete` になる。英語名のみ、パスと同じ仮名、保護のため非表示になった名前は不足として扱う。日本語の文字種や翻訳の品質は判定しない。

### CI での確認

次の例は [表示定義済みのカタログ](../samples/display-catalogs/starter.catalog.yaml) を使うため終了 0 になる。自分の設計とカタログに置き換え、CI で終了コードをそのまま扱える。

```sh
infraspeckit catalog coverage samples/starter.yaml --catalog samples/display-catalogs --format json
```

| 終了 | `status` | 確認する内容 |
| --- | --- | --- |
| 0 | `complete` | 全グループで表示名が揃った |
| 1 | `incomplete` | `groups[].missingPaths` を確認。型未登録や API 版不一致の場合は対応する定義を用意する |
| 2 | `error` | 入力や検証の問題で集計できない。`groups` は空で、`errorCodes` に原因を示す。引数自体が不正な場合は標準エラーに使い方を表示し、JSON は出さない |

[出力スキーマ](../schemas/catalog-coverage.schema.json) の `groups` は provider・リソース型・API 版の順に文字列の序数順で並ぶ。`totalPaths` はその組み合わせで帳票に現れるパスの重複を除いた件数。`missingPaths` は各リソースの `expected` を起点とする JSON Pointer を重複なく序数順で返す。配列の添字は設計上の位置を示す。

各グループの `status` は `matched`（適用した版は `catalogVersion`）、`notFound`（型未登録）、`apiVersionMismatch`（API 版不一致）のいずれか。後二者は他の定義を流用せず、全項目を不足とする。複数のカタログ版が該当する場合は `--catalog-version` で指定する。指定先の破損・重複、選択した版がない場合、設計や組織ルールの違反は終了 2 になる。[診断コード](validation-rules.md) と同じ入力での `validate` を確認する。

設定値、照合キーの実値、論理 ID は表示しない。自動保護と**一致した**カタログの機密指定は親パスまでを対象とする。型、版、パス自体を安全に表示できない場合は `protectedIdentifier` で集計を停止する。マップのキーに秘密を含めない。

表示名を付けても API の検証範囲は変わらない。API の定義漏れは別途 `validate --catalog <path> --strict` で検査する。`catalog coverage` では `--strict` を受け付けない。

## 表示カタログの編集箇所を確認する

設計を変更した後、既存のカタログのどこに日本語名を補うかを標準出力で確認できる。ローカルの設計とカタログを読み取るだけで、ファイルの生成・変更やクラウドへの接続は行わない。

[サンプルの準備](../README.md#目的別の使い方)を済ませ、`samples` があるフォルダーで次を実行する。

```sh
infraspeckit catalog plan samples/widgets.yaml --catalog samples/catalogs --catalog-version 2026.12
```

```text
azure | Example.Provider/widgets | API 2099-01-01 | catalog 2026.12
  ADD     /properties/featureEnabled
```

この例は終了 1。対象は [widgets.catalog.yaml](../samples/catalogs/widgets.catalog.yaml) の `display` で、登録済みの「容量」は変更せず、`/properties/featureEnabled` の定義を追加する。編集後に同じコマンドで再確認する。

| 表示 | 確認・編集する内容 |
| --- | --- |
| `ADD` | このパスの `display` 項目を新規に追加し、`name.ja` を付ける |
| `UPDATE` | 既存の項目に `name.ja` を追加するか仮名を直す。英語名や分類を残し、同じパスを重複登録しない |
| `REVIEW` | 保護対象のため人が確認する。秘密を名前や説明に転記しない |
| `No matching catalog` | 型未登録（`type not registered`）または API 版違い（`API version mismatch`）。一致する定義を用意する。別の版には編集を提案しない |
| `No edits needed.` | このグループに表示名の不足はない。API の登録範囲は別途 `validate --strict` で確認する |

終了 0 は全グループで編集不要、終了 1 は1件以上の編集・確認が必要な場合で、どちらも標準エラーは空。既定のテキストでは終了 2 のとき標準出力が空で、標準エラーに入力エラーのコードまたは引数の使い方を表示する。例えば存在しないカタログ版を指定すると `ISK305` になり、他のグループの一覧も出力しない。

グループとパスの順序・保護範囲は [`catalog coverage`](#表示名の不足を確認する) と共通。設計値、実 ID、既存ラベルの内容は出力しない。型、版、マップのキーには秘密を書かない。`--output`、`--strict` は受け付けない。

### 編集案の JSON

1.4.0 は `catalog plan` の `--format` に未対応。1.5.0 以降では上の例に `--format json` を加えると、[専用スキーマ](../schemas/catalog-plan.schema.json)に従って標準出力に次の内容を返す。既定は `text`。不足パスだけが必要な場合は従来の `catalog coverage --format json` を使う。

```json
{
  "status": "incomplete",
  "groups": [{
    "provider": "azure",
    "resourceType": "Example.Provider/widgets",
    "apiVersion": "2099-01-01",
    "status": "matched",
    "catalogVersion": "2026.12",
    "edits": [{"path": "/properties/featureEnabled", "kind": "add"}]
  }],
  "errorCodes": []
}
```

- 全体の `status` は `complete`（終了 0）、`incomplete`（1）、`error`（2）。入力ファイルや版の選択に問題があるときは `groups` を空にし、`errorCodes` にコードだけを返す。引数誤りでは従来どおり標準エラーに使い方を出し、JSON は返さない。
- グループの `status` が `matched` なら、`edits` をパス順に読み、`add` は追加、`update` は修正、`review` は人に確認する。複数対象の同一パスはまとめて要確認を優先する。
- `notFound`（型未登録）と `apiVersionMismatch`（API 版違い）では `catalogVersion` は null、`edits` は空。グループの状態を確認してから[編集を進める](tutorial.md#json-で編集案を読み分ける)。

## 構成テストの事前検査

0.4.0 で追加。設計 YAML から構成テストの準備と追加検査の式を確認する。任意で[保存 JSON](offline-test.md#保存-json-の事前検査)か [Azure 対応表](azure-test.md#対応表のオフライン検査)の片方を指定できる。両方の指定は引数エラー。[公開版 CLI](../README.md#インストール) と[サンプル](tutorial.md#準備)を用意し、`samples` の親フォルダーで実行する。

```sh
infraspeckit preflight samples/storage.yaml
infraspeckit preflight samples/widgets.yaml --format json
infraspeckit preflight samples/storage.yaml --snapshot samples/offline/storage.json --format json
infraspeckit preflight samples/storage.yaml --azure samples/offline/storage.bindings.json --format json
```

`validate` と同じ基本検証を通った後、各 `assertions` の `exists` 式を [test と同じ規則](offline-test.md)で解析する。ルート、子の名前、単一の配列添字、ワイルドカードを使用できる。上限は 1024 UTF-16 コード単位かつ64段。例えば `$.tags.Owner` は使用でき、再帰を含む `$..Owner` は終了 1 になる。値の比較や項目の存在確認は行わない。

| 終了コード | status | 意味 |
| --- | --- | --- |
| 0 | ready | 指定した範囲で問題を検出しなかった。追加検査0件も含む |
| 1 | incomplete | 保存 JSON に意図的な除外だけがある。全件除外を含む |
| 1 | invalid | 設計・式・保存 JSON・Azure 対応表の構造や対応に不備がある。除外と不備が混在する場合も含む |
| 2 | error | 入力を読み取れない（ISK001）、または処理を完了できない（ISK002）。引数エラー時は使い方を標準エラーに出し、JSON は生成しない |

既定はテキスト。`--format json` では[事前検査スキーマ](../schemas/preflight.schema.json)に従う JSON 文書1個を標準出力に書く。Storage の例のコピーで `$.tags.Owner` を `$..Owner` に変更した場合の結果を示す。

```json
{
  "status": "invalid",
  "assertionsChecked": 1,
  "diagnostics": [
    { "code": "invalidOrUnsupportedPath", "path": "/resources/0/assertions/0/path", "line": null, "column": null }
  ],
  "scope": "design",
  "testExecuted": false
}
```

- `assertionsChecked` は不正な式を含む解析件数。基本検証で失敗した場合は 0。[診断コード](validation-rules.md)と、取得できた行・列（1 始まり）を行・列・コード・パス順に返す。必須項目の欠落（ISK201）には欠けた項目のパスを付ける。
- 式の診断はリソースと追加検査の記載順。`path` は設計内の JSON Pointer（添字は 0 始まり）で、式の原文や論理 ID は出力しない。
- `scope` は設計だけなら `design`、`--snapshot` 指定時は `snapshot`、`--azure` 指定時は `azure`。`testExecuted` は常に `false`。認証・通信は行わない。API 制約や組織ルールは別途 `validate --catalog`、構成の合否は `test` で確認する。
- `azure` の場合だけ `notChecked` に未確認事項が入る。リソースの存在、権限、GET 応答の安全性は `ready` でも未確認。[設計方針](adr/0019-preflight.md)を参照。

## 構成テスト

`test` は [保存 JSON](offline-test.md) の `--snapshot` と [Azure からの取得](azure-test.md) の `--azure` のうち片方を必須とする。既定ではテキスト、`--format json` では[テスト結果スキーマ](../schemas/test-result.schema.json)に従う JSON 文書1個を出力する。終了コードは全件 PASS が 0、FAIL または SKIP を含む場合が 1、ERROR または引数エラーが 2。引数エラーは標準エラーのみに出力する。設計自体が不正なら `invalidDesign` になるので、詳細は `validate` で確認する。

## テスト実行結果の比較

`compare-results`（1.3.0 以降）は前回と今回の `test --evidence` と当時の設計をローカルで照合する。[演習と判定規則](review.md#前回と今回のテスト結果を比較する)を参照。設計が異なる場合は前回を `--previous-design`、今回を `--design` に指定する。

1.4.0 以降では [比較 HTML に項目名を添える](review.md#比較-html-に項目名を添える)ことができる。1.3.0 では次の2オプションを省略する。

- `--catalog` は `--report` と併用し、ローカルの YAML かディレクトリを指定する。今回の設計と一致した通常の設定に日本語名を添える。未登録の設定、追加確認、比較不能、保護対象には名前を補わない。
- `--catalog-version` は `--catalog` が必要。カタログが壊れている、版を一意に選べない、指定版がない場合は終了 2。診断だけを出し、既存ファイルを保持する。有効な指定で変わるのは比較 HTML のみ。

既定のテキストは集計と継続合格以外の明細を表示する。`--format json` は[比較結果のスキーマ](../schemas/result-comparison.schema.json)に従い、全件を論理 ID・パス・追加確認 ID の序数順に出力する。`--report` は新規のローカル HTML に全件を保存する。両方を併用できる。

| 終了コード | 意味 |
| --- | --- |
| 0 | 全件が継続合格または解消 |
| 1 | 新規・継続の不一致または比較不能がある |
| 2 | 通常比較でどちらかの実行に ERROR がある場合は比較結果を出力する。引数・入力・保存が不正な場合は診断を標準エラーに出し、結果を出力しない |

### 保存 JSON から判定を再現する

1.7.0 から利用できる任意検査。`compare-results --help` で両オプションを確認する。

```sh
infraspeckit compare-results before.json after.json --previous-design before.yaml --design after.yaml --before-snapshot before.snapshot.json --after-snapshot after.snapshot.json --format json
```

| 順序 | テスト証跡 | 実行時の設計 | テストに使った保存 JSON |
| --- | --- | --- | --- |
| 前回 | 第1引数 | `--previous-design` | `--before-snapshot` |
| 今回 | 第2引数 | `--design` | `--after-snapshot` |

保存 JSON を片方でも指定した場合は表の6入力が必要。同じ設計なら両方に同じファイルを指定する。Azure 証跡、Azure 対応表と設計差分だけの証跡は使えない。認証・通信は行わない。

現在の版で両回の検査を再実行し、各証跡の `result` と照合する。論理 ID・パス・追加確認 ID・状態・理由ごとに出現回数を比較する。順序は問わない。`test --baseline` の設計差分は再計算しない。

- 一致したら、元の証跡で通常の比較を行う。FAIL は再現できれば比較対象になり、SKIP は未検証のまま。表示カタログ、比較 JSON と HTML の規則は同じ。
- **この検査での終了 2** は、入力の不備、片側でも ERROR がある場合、判定の食い違い、出力失敗など。標準エラーを確認する。照合中止時に比較結果や新しい HTML は生成されない。
- 異なる入力でも全判定が一致する場合がある。取得元、実行版、実行順は[記録](review.md#pr-review)と照合する。[演習](tutorial.md#replay)で確認できる。

<a id="history"></a>

## 配列の照合・実行履歴・共有用の要約（1.8.0 以降）

[1.8.0 以降を導入](../README.md#インストール)し、 `compare-results --help` と `compare-history --help` を確認する。[演習](tutorial.md#history)では並べ替えを含む4回の実行を使う。

```sh
infraspeckit compare-results a.json b.json --previous-design a.yaml --design b.yaml --before-snapshot a.snapshot.json --after-snapshot b.snapshot.json --match-array-keys --format json --report pair.html --markdown pair.md
infraspeckit compare-history runs.json --format json --report history.html --markdown history.md
```

### 実行一覧

[一覧スキーマ](../schemas/history-manifest.schema.json)の `runs` に保存 JSON 由来の設計・テスト証跡を3回以上、古い順に明記する。以下は再現検査を省いた例。

```json
{
  "runs": [
    {"design":"a.yaml","evidence":"a.json"},
    {"design":"b.yaml","evidence":"b.json"},
    {"design":"b.yaml","evidence":"c.json"}
  ]
}
```

- UTF-8 のローカルファイルを使う。一覧内は一覧のあるディレクトリを基準に、その配下の相対パスを `/` 区切りで指定する。空白だけの名前、絶対パス、親参照、バックスラッシュ、コロン、重複キー、未知の項目、Azure 証跡は拒否する。信頼できる一覧と参照先を使い、リモートのマウントやリンクを含めない。
- 各回に `"snapshot":"a.snapshot.json"` のように当時の保存 JSON を指定すると全回の判定を再現する。一部だけの指定はエラー。再現できても入力の出所や値の同一性を保証しない。
- `--match-array-keys` は2回比較では上記の両設計と両保存 JSON、履歴では全回の保存 JSON が必須。対象と各階層の `arrayMatching` のキー名が同じとき、一意の文字列キーで対応する要素内の同じ期待値の単純な設定だけを比較する。規則なし、キーの追加・削除、設計値変更、保護対象、配列全体の検査、添字の追加確認は解消に数えない。
- 既定はテキスト。`--format json` の[履歴](../schemas/result-history.schema.json)は `runs` の判定・集計と、隣り合う N−1 個の `intervals` を分ける。各区間は同じ2回の[通常比較](../schemas/result-comparison.schema.json)または[キー照合](../schemas/keyed-comparison.schema.json)と一致する。後者のみ `path` が `beforePath` と `afterPath` に変わる。設計側のパスで、片側の記録がなければその側は null。
- 2回比較と履歴の `--report`（.html）と `--markdown`（.md）はそれぞれ任意。出力先は作業ディレクトリ基準の未使用のローカルファイル。カタログは2回比較の HTML だけに指定できる。Markdown は固定文言と集計だけを書き出す。自動投稿しない。
- 終了コードは全区間の最大値。全区間が解消・継続合格だけなら 0、不一致・比較不能があれば 1。通常比較で途中に ERROR があれば結果を伴う 2。入力不正、再現時の ERROR・判定不一致なら 2 で全体を中止し、部分的な履歴や要約を出さない。

<a id="design-review"></a>

## 設計変更の確認（1.9.0 以降）

旧版を指定する順序は `render` と `diff` で異なる。[設計レビューの演習](review.md#design-review)を参照。

- `render <新版> --baseline <旧版>` は、新版の Excel、HTML 設計書、HTML テスト仕様書に設計差分を追加する。旧設計の基本検証に加え、新版には指定したカタログ・版・厳密検証・管理対象の表示設定を適用する。旧設計の不備や保護後の論理 ID の衝突は終了1、読み込みや保存の失敗は終了2。`--json` は従来の診断形式。構成テストは実行しない。
- `diff <旧版> <新版> --markdown <新規ファイル.md>` は件数だけの要約をローカルに作る。単独でも `--report` や `--evidence` と併用してもよい。要件・追加確認はリソース領域に含める。差分があっても生成成功で終了0。既存の証跡形式は維持する。

## 設計差分・テスト報告書

`--report` は HTML、`--evidence` は JSON の新規ファイルを指定する。`diff` は上記の `--markdown` を含む出力のうち1つ以上、`test --baseline` は `--report` または `--evidence` が必要。`diff` は差分の有無を問わず生成成功で終了 0、エラーで 2。`test` は新版の判定に従い、報告用の設計が不正な場合は `invalidReviewDesign`、保存できない場合は `reportFailed` で終了 2。[出力仕様と使用例](review.md)を参照。

0.5.0 以降では `test --report` に `--catalog` を指定すると、[設計項目名とパス](review.md#設計項目名で確認する)を併記できる。版を固定する場合は `--catalog-version` を併用する。カタログの選択に失敗すると取得前に終了 2。API 制約と組織ルールの検証には `validate --catalog` を使う。0.4.0 以前の `test` では両オプションを省く。

## 帳票の生成

`render` は同じオプションの `validate` が成功する場合にのみ出力する。`--format` の既定は `xlsx`。出力先は形式に合う拡張子の新規ローカルファイルとする。親ディレクトリは必要に応じて作成し、同じディレクトリで書き込みを終えてから指定名に変更する。既存ファイルや拡張子の不一致は ISK003 となる。[管理対象の表示](#管理対象の表示)と[機密情報の扱い](#機密情報の扱い)は全形式共通。

[`arrayMatching`](specification-format.md#配列のキー照合) のあるリソースに「配列の照合規則」を表示する。Excel の種別ごとの設定表、HTML 設計書、HTML テスト仕様書で、設定項目の前に対象パス、照合キー名、順序の扱いを示す。照合キーの実値は非表示。保護対象の配下では子パスとキー名も伏せる。規則の表示に実測値は使わない。

## HTML 設計書とテスト仕様書

各コマンドは UTF-8 の単一 `.html` ファイルを生成する。CSS を内蔵し、JavaScript や外部通信を使わない。[実行例](tutorial.md)を参照。

| 形式 | リソースごとの表示 |
| --- | --- |
| `--format html` | 設計の用途・理由・備考、分類、設定項目とパス、表示用の設計値と元の値・型、設定の意味 |
| `--format test-spec` | 設計値を照合するための番号、確認項目とパス、元の期待値・型、確認条件。照合キーの値は非表示、その他のマスクされた値は別途確認と表示 |

両文書とも `resources[].id` と `expected` からの JSON Pointer で設定を特定する。番号は文書内の表示順で、項目の追加や並べ替えで変わる。カタログに日本語名がない場合はパスを使う。`design.requirements` はリソース単位の要件で、要件対応表から該当する全リソースへ移動できる。管理対象一覧や変更履歴は定義がある場合に表示する。

`assertions` は両文書の「追加確認」に確認 ID、JSONPath、存在条件（`exists`）、説明を掲載する。式の評価、実測値の取得、合否判定は行わない。終了コード 0 は文書の生成成功を示す。

## Excel 出力

`--format xlsx` は `.xlsx` ファイルを生成する。[Excel のセル長上限](https://support.microsoft.com/en-us/excel/excel-specifications-and-limits)を超える入力は ISK003 となる。

| シート | 内容 |
| --- | --- |
| 設計概要 | 1.0 は表紙とリソース一覧。1.1 はプロジェクト、環境、管理対象とリソースの件数、種別ごとの目次 |
| 変更履歴（任意） | 変更日・版・変更者・概要を一覧表示。詳細へのリンクと一覧への戻り先を付ける |
| 管理対象一覧（1.1） | プロバイダー別に管理対象名、管理対象 ID、所属情報、リソース数を表示 |
| リソース一覧（1.1） | 種別や管理対象で絞り込み可能。種別から設定表の該当箇所へ、管理対象から所属先へ移動できる |
| 種別ごとの設定表 | リソースごとに対象・用途・設計理由・関連要件 ID・備考をまとめ、その下に分類・設定項目・設計値を並べる。説明がある場合は「設定の意味」も表示する |
| API参照 | 論理 ID、API パス、表示名への変換前の値、型、リソース種別、API 版、カタログ版を絞り込める。論理 ID から設定表に戻れる |

1.0 でリソースが1件のときだけ設定表を初期表示に指定する。その他は設計概要から開く。プレビューアによっては常に先頭シートから開く。種別はプロバイダーと完全な型名でグループ化し、[カタログの表示名](catalog-format.md#設定表の表示)がない場合や同じ型で表示名が異なる場合は、型名の最後の区切り以降をシート名に使う。禁止文字を置き換え、31文字以内に収め、名前の衝突には連番を付ける。

例えば4種類を各1件定義すると、1.0 では計6枚、1.1 では計8枚になる。同一プロバイダーの同じ型を2件定義すると、管理対象が異なる場合も1枚の設定表に YAML の記述順で縦に並ぶ。

各リソース内では `display.order` の小さい順、同順位や未指定のものは YAML 順に出力する。日本語名がない場合は JSON Pointer、分類の既定は「一般」。設計値の原文は `expected` に記述し、分類・項目名・表示用の値・説明は[カタログの表示定義](catalog-format.md#設定表の表示)を同じ型・API 版のリソース間で共有する。

マップと配列は末端ごとに1行とする。未指定の項目は追加しない。空のマップ・配列と空文字列はそれぞれ `{}`、`[]`、`""` と表示する。型列で数値と文字列などを区別できる。設計値はすべて文字列セルに書き込み、式やリンクとして実行しない。編集した結果を YAML に戻す機能はない。

### 設定表の印刷

1.2.0 から通常の `render` で A4 横向きの印刷範囲を設定する。例えば [targets.yaml](../samples/targets.yaml) では同じシートの業務データと監査ログを別々のページで読める。長い表の続きには、リソース名、論理 ID、指定があれば管理対象、表ごとの列見出しを再掲する。リソース一覧や API 参照のリンクは各リソースの先頭に移動する。

用途、設計理由、関連要件 ID、備考や管理対象の説明欄が長い場合は複数行に分けて「（続き）」を付ける。設定値そのものは1セルに保つ。極端に長い値は数式バーでも確認する。プリンターやフォントで折り返しや縮尺が変わるため、配布前に印刷プレビューで確認する。[確認条件と結果](workflow-acceptance.md#120-向けの印刷確認)も参照。

### 変更履歴の表示

[changeHistory](specification-format.md#設計の変更履歴) が1件以上ある場合は上記の枚数に1枚追加し、設計概要の次に置く。未指定と空配列は追加なし。設計概要から内部リンクで移動できる。一覧は変更日の降順で、日付や変更者で絞り込める。

長い概要や複数行の概要は一覧に冒頭と「…」を表示し、同じシートの下部に全文を掲載する。`details` も下部に置き、長文や改行の多い文章は複数の行に分ける。履歴の本文はマスキング後に分割する。改行コードは LF に統一される。Excel の最大行数を超える設計は出力できない。

1.2.0 から、一覧の掲載順に「詳細 1」などの番号を付ける。本文の各段落には同じ番号と版（未指定なら日付）を表示し、選択すると一覧の該当行へ戻る。番号は出力ごとに付け直すため、改訂の固定 ID には使えない。

### 管理対象の表示

設計 1.1 では [Azure](../providers/azure.yaml) と[架空のプロバイダー](../providers/example.yaml)の表示定義を同梱する。`--providers` でローカルの YAML ファイルまたはディレクトリ直下の .yaml / .yml を読み、指定したプロバイダー単位で定義を置き換える。省いたプロバイダーには同梱定義を使う。検証は `validate` と `render` に共通。1.0 ではこのオプションと `--include-scope-ids` を使用できない。

[表示スキーマ](../schemas/provider.schema.json)の `displayName` がプロバイダーの表示名。各 `scopeFields` は `key` で scope の項目を参照し、`label` を見出しに使う。`order` の昇順、同順位は定義順。未知のキー、重複キー・ラベル、同じプロバイダーの複数定義はエラー。定義に含めた項目のうち、通常は `visibleByDefault` が true（既定）の項目を表示する。値が全対象で未指定の列は省く。管理対象一覧と各リソースの設定表に同じ表示規則を使う。

### 機密情報の扱い

主入力を含むすべてのファイル引数で URL と UNC 形式を拒否する。パス文字列の検査であり、シンボリックリンクやマウント先の信頼性は利用者が確認する。

診断と未登録パスでは、既知の機密キーや適用したカタログの機密項目より下のパスを親までに短縮する。複数の判定に同じパスが出ることがある。元のデータに対する検証は継続する。認証情報の形式を含む識別子などをマスクし、機密キーを参照する追加確認の式も伏せる。

カタログの有無にかかわらず、パスワード、トークン、秘密鍵、接続文字列などの典型的なキーや、一部の資格情報形式を検出して `[MASKED]` と表示する。マスク対象のマップ・配列は1行にまとめ、子の値を出さない。

管理対象の `subscriptionId` と `accountId` は、表示定義に含まれていても既定では出力しない。1.1 の `render --include-scope-ids` を指定すると、表示定義にある ID 項目を `visibleByDefault` にかかわらず出力する。環境変数形式の文字列は展開しない。管理対象 ID（`targets[].id`）は参照名として常に表示されるため、実 ID を転記しないこと。

組織固有の項目は[カタログ](catalog-format.md)に `sensitive: true` を設定する。未指定のカタログや版が一致しない定義の保護は適用されない。自動検出には見落としや誤検出がある。ファイル名、識別子、キー名、自由記述欄も含め秘密の実値は入力せず、共有前に必ず確認する。

## 外部カタログを使う場合

カタログ未指定時も、基本構造、論理 ID の一意性、管理対象の参照、`expected` 内の配列に対するキー照合の指定を検査する。成功時の JSON は `{"valid":true,"diagnostics":[]}` となる。型別の API 制約や組織ルールはカタログを指定した範囲で検査する。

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

`matched` は型と版に一致する定義があることを示す。[表示名だけのカタログ](catalog-format.md#表示名だけで始める)でも一致する。検証の成否は `valid` で、API 定義の対象外は `unregisteredPaths` で確認する。`notFound`（型未登録）と `apiVersionMismatch`（API 版不一致）では file と catalogVersion が null になり、そのリソースの設計値と組織ルールは検査しない。

`unregisteredPaths` は各 `expected` からの JSON Pointer。値の末端（空のマップ・配列を含む）のうち、API 定義に一致するパスがないものを列挙する。定義済みパスの親コンテナは除く。値そのものは出力しない。

[実行手順](../README.md)・[診断コード](validation-rules.md)

`catalog list`、`catalog describe` は候補であり、現行 CLI では使用できない。
