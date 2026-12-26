# 変更履歴

## 1.9.0

2026-12-26 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.9.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.9.0)

- [設計変更レビュー](docs/review.md#design-review) を追加した。`render 新版.yaml --baseline 旧版.yaml` で Excel の「設計差分」シート、HTML 設計書とテスト仕様書の変更一覧から新版の該当箇所に移動できる。手書きの変更履歴は独立して残る。
- 追加・削除・変更・型変更を区別し、管理対象や要件の変更も示す。キー付き配列の移動後に設定が変わると、旧位置と新位置を併記する。削除した項目から同じ位置の別の要素には移動しない。
- `--catalog` を併用すると、表示名の編集候補を新版全体と変更分に分けて確認できる。候補には差分番号を添える。カタログは自動で書き換えない。
- [`diff 旧版.yaml 新版.yaml --markdown summary.md`](docs/cli-reference.md#design-review) で PR 用に件数だけを保存できる。設定値や識別子は含めない。外部への投稿や構成テストは行わない。
- **1.8.0 からの移行**　設計 YAML、カタログ、保存 JSON、Azure 対応表、テスト証跡は変換不要。新しいオプションを省略した場合の出力、差分の証跡 JSON と終了コードを維持する。
- `dnx` は `infraspeckit@1.9.0` を指定し、グローバルツールは `dotnet tool update --global infraspeckit --version 1.9.0` で更新する。単体版は ZIP の SHA-256 を照合し、新しいフォルダーに展開する。
- .NET Tool は .NET 10 SDK を使用する。単体版の正式対応は Ubuntu 24.04（glibc 2.39）の x64・Arm64。Windows・macOS の x64・Arm64 は参考配布で、配布用のコード署名・公証は行っていない。

## 1.8.0

2026-12-26 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.8.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.8.0)

- [比較 HTML](docs/review.md#比較不能の読み方) に、比較不能の明細行数と識別できる論理 ID 数を分けて表示する。ID から該当行へ移動でき、実行全体のエラーや識別不能の行も別に確認できる。
- `compare-results --match-array-keys` で、並べ替えた配列要素の設定を前後の設計パスで追える。両回の設計と保存 JSON で判定を再現し、同じ対象・同じキー規則で対応が確定した項目だけを比較する。[キー照合時の JSON](https://github.com/yomacky95/infra-spec-kit/blob/v1.8.0/schemas/keyed-comparison.schema.json) は `path` を `beforePath` と `afterPath` に分ける。
- [`compare-history`](docs/cli-reference.md#history) を追加した。保存 JSON 由来の3回以上の設計・証跡を指定順に読み、隣り合う実行を比較する。途中の解消や新規不一致を [4回の演習](docs/tutorial.md#history) で確認できる。Azure 実測の履歴は対象外。
- 2回比較と履歴の `--markdown` は、件数と確認事項を新しいローカルファイルに書き出す。設定値や論理 ID は転記せず、外部に投稿しない。
- **1.7.0 からの移行**　設計 YAML、保存 JSON、カタログ、Azure 対応表、テスト証跡は変換不要。既定の2回比較の判定、テキスト、JSON、終了コードを維持する。キー照合と履歴は任意。
- `dnx` は `infraspeckit@1.8.0` を指定し、グローバルツールは `dotnet tool update --global infraspeckit --version 1.8.0` で更新する。単体版は ZIP の SHA-256 を照合し、新しいフォルダーに展開する。
- .NET Tool は .NET 10 SDK を使用する。単体版の正式対応は Ubuntu 24.04（glibc 2.39）の x64・Arm64。Windows・macOS の x64・Arm64 は参考配布で、配布用のコード署名・公証は行っていない。

## 1.7.0

2026-12-25 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.7.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.7.0)

- `compare-results` に[保存 JSON から判定を再現するオプション](docs/cli-reference.md#保存-json-から判定を再現する)を追加した。前回と今回の保存 JSON を `--before-snapshot` と `--after-snapshot` に、それぞれの設計を `--previous-design` と `--design` に指定する。同じ設計でも両方に指定する。Azure 実測の証跡と対応表は対象外。
- 検査ごとに状態・理由・出現回数を証跡と照合する。FAIL も再現できれば比較に進み、SKIP は比較不能のまま扱う。入力不備、ERROR、判定の食い違いがあれば終了コード 2 で比較前に中止し、比較 JSON と HTML を生成しない。
- [取り違えを試す演習](docs/tutorial.md#replay)とエージェント向けの手順を追加した。同じ判定になる別の入力や前後一式の入れ替えは検出できないため、[実行時の記録](docs/review.md#pr-review)も確認する。
- **1.6.0 からの移行**　設計 YAML、カタログ、保存 JSON、Azure 対応表、テスト証跡は変換不要。オプションを省いた比較の動作、終了コード、JSON スキーマは変わらない。
- `dnx` は `infraspeckit@1.7.0` を指定し、グローバルツールは `dotnet tool update --global infraspeckit --version 1.7.0` で更新する。単体版は ZIP の SHA-256 を照合後、新しいフォルダーに展開する。
- .NET Tool は .NET 10 SDK を使用する。単体版の正式対応は Ubuntu 24.04（glibc 2.39）の x64・Arm64。Windows・macOS の x64・Arm64 は参考配布で、配布用のコード署名・公証は行っていない。

## 1.6.0

2026-12-25 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.6.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.6.0)

- [PR レビューの判断表と記入例](docs/review.md#pr-review)を追加した。設計差分、事前検査、テスト、前後の比較で終了コードが示す意味と、除外や取得エラーがあるときの確認先をまとめた。
- [同じ前回から2通りを比べる演習](docs/tutorial.md#テストが合格に変わった理由を調べる)を追加した。今回のテストが合格でも、期待値だけを変えた検査は比較不能になる。設計が異なる場合は `--previous-design` に旧版、`--design` に新版を指定する。
- エージェント向けの同梱手順に、設計と証跡の対応確認、比較を保留する条件、PR で共有する情報の範囲を追加した。導入済みの手順を更新するには、空の作業先に展開して差分を取り込む。
- **1.5.0 からの移行**　設計 YAML、カタログ、保存 JSON、Azure 対応表、テスト証跡は変換不要。CLI の引数、判定規則、終了コード、JSON スキーマは変わらない。
- `dnx` は `infraspeckit@1.6.0` を指定し、グローバルツールは `dotnet tool update --global infraspeckit --version 1.6.0` で更新する。単体版は ZIP の SHA-256 を照合後、新しいフォルダーに展開する。
- .NET Tool は .NET 10 SDK を使用する。単体版の正式対応は Ubuntu 24.04（glibc 2.39）の x64・Arm64。Windows・macOS の x64・Arm64 は参考配布で、配布用のコード署名・公証は行っていない。

## 1.5.0

2026-12-24 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.5.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.5.0)

- [表示カタログの編集案](docs/cli-reference.md#編集案の-json)を `catalog plan --format json` で取得できるようにした。CI や AI エージェントは、追加（`add`）、修正（`update`）、人の確認が必要な項目（`review`）を区別できる。既存の YAML は変更しない。
- 型未登録または API 版違いのグループには編集を提案しない。編集案が空でもグループの状態を確認する。全件充足は終了 0、不足や未一致は 1、入力エラーは 2。設定値・表示名・保護対象の子パスを編集案に含めない。
- `skill install` で導入例の版番号を更新する際、過去の機能説明まで書き換わる問題を修正した。導入済みの手順は上書きしない。空の作業先に展開し、独自の編集を残して差分を取り込める。
- **1.4.0 からの移行**　設計 YAML、カタログ、保存 JSON、Azure 対応表、テスト証跡は変換不要。`catalog plan` の既定のテキストと `catalog coverage` の JSON は変わらない。1.4.0 で `catalog plan` を使う場合は `--format` を省略する。
- `dnx` は `infraspeckit@1.5.0` を指定し、グローバルツールは `dotnet tool update --global infraspeckit --version 1.5.0` で更新する。単体版は ZIP の SHA-256 を照合後、新しいフォルダーに展開する。
- .NET Tool は .NET 10 SDK を使用する。単体版の正式対応は Ubuntu 24.04（glibc 2.39）の x64・Arm64。Windows・macOS の x64・Arm64 は参考配布で、配布用のコード署名・公証は行っていない。

## 1.4.0

2026-12-24 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.4.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.4.0)

- [テスト結果の比較 HTML](docs/review.md#比較-html-に項目名を添える) に、設計書や単回の報告書と同じ日本語の設定項目名を表示できるようにした。`compare-results --report` に `--catalog` を追加すると、今回の設計に対応する名前と元のパスが並ぶ。複数の版がある場合は `--catalog-version` で選択する。
- 表示名は比較できた通常の設定に限る。追加確認、比較不能、未登録の項目、保護対象には名前を補わない。機密指定した親の下は比較 HTML で親までを示す。定義の破損や競合、指定版の選択失敗では終了 2 となり、結果を作らない。
- **1.3.0 からの移行**　設計 YAML、カタログ、保存 JSON、Azure 対応表、テスト証跡は変換不要。カタログを省くと従来の表示になる。表示名を付けても再取得・再評価は行わず、テキスト、比較 JSON、判定と終了コードは変わらない。
- `dnx` は `infraspeckit@1.4.0` を指定し、グローバルツールは `dotnet tool update --global infraspeckit --version 1.4.0` で更新する。単体版は ZIP の SHA-256 を照合後、新しいフォルダーに展開する。
- .NET Tool は .NET 10 SDK を使用する。単体版の正式対応は Ubuntu 24.04（glibc 2.39）の x64・Arm64。Windows・macOS の x64・Arm64 は参考配布で、配布用のコード署名・公証は行っていない。

## 1.3.0

2026-12-23 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.3.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.3.0)

- [`compare-results`](docs/review.md#前回と今回のテスト結果を比較する) を追加した。前回と今回の `test --evidence` を指定すると、新たな不一致・継続中の不一致・解消・継続合格・比較不能をテキスト、JSON、HTML で確認できる。
- 今回の設計を `--design` に指定する。前回の設計が異なる場合は `--previous-design` に当時の YAML を指定する。Azure 実測の証跡では当時の対応表を `--before-bindings` と `--after-bindings` に渡す。比較はオフラインで行う。対象の変更、配列の要素、除外、取得失敗、片方だけの記録は解消に含めない。
- YamlDotNet を 18.1.1 から 18.1.2 に更新した。
- **1.2.0 からの移行**　設計 YAML、カタログ、保存 JSON、Azure 対応表、テスト証跡は変換不要。既存の `test --baseline` は引き続き設計差分を扱う。テスト結果を比較するには当時の設計と証跡を保管する。
- `dnx` は `infraspeckit@1.3.0` を指定し、グローバルツールは `dotnet tool update --global infraspeckit --version 1.3.0` で更新する。単体版は ZIP の SHA-256 を照合後、新しいフォルダーに展開する。
- .NET Tool は .NET 10 SDK を使用する。単体版の正式対応は Ubuntu 24.04（glibc 2.39）の x64・Arm64。Windows・macOS の x64・Arm64 は参考配布で、配布用のコード署名・公証は行っていない。

## 1.2.0

2026-12-21 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.2.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.2.0)

- Excel の設定表をリソース単位で印刷できるようにした。同じ種別を1シートにまとめ、長い表の続きにもリソース名、論理 ID、指定された管理対象と列見出しを表示する。A4 横向きで、塗りつぶしを外しても太字と罫線で見出しを区別できる。
- 設計理由や備考などの長文を分割した。変更履歴の各段落から、詳細番号と版（未指定なら日付）を確認し、一覧の該当行へ戻れる。
- **1.1.0 からの移行**　設計 YAML、カタログ、保存 JSON、Azure 対応表は変換不要。CLI の引数・判定規則・終了コード・JSON 形式に変更はない。Excel の行番号やページ数が変わるため、固定セルを参照する集計や独自の印刷設定は見直す。極端に長い設定値は数式バーでも確認する。
- `dnx` は `infraspeckit@1.2.0` を指定し、グローバルツールは `dotnet tool update --global infraspeckit --version 1.2.0` で更新する。単体版は ZIP の SHA-256 を照合後、新しいフォルダーに展開する。
- .NET Tool は .NET 10 SDK を使用する。単体版の正式対応は Ubuntu 24.04（glibc 2.39）の x64・Arm64。Windows・macOS の x64・Arm64 は参考配布で、配布用のコード署名・公証は行っていない。

## 1.1.0

2026-12-21 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.1.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.1.0)

- 設計変更後に `catalog plan <file> --catalog <path>` で表示カタログの編集箇所を確認できるようにした。表示定義の追加（`ADD`）、日本語名の補完・修正（`UPDATE`）、保護対象の確認（`REVIEW`）を区別する。ファイルは書き換えず、別の API 版の定義は流用しない。
- 編集不要なら終了 0、編集・確認が必要な場合や該当カタログがない場合は 1、入力や読み込みのエラーは 2。CI での集計には引き続き `catalog coverage --format json` を使える。チュートリアルと同梱 Skill に編集前後の見本と検証手順を追加した。
- **1.0.0 からの移行**　設計 YAML、カタログ、保存 JSON、Azure 対応表は変換不要。既存の判定規則、終了コード、JSON 形式に変更はない。`dnx` は `infraspeckit@1.1.0` を指定し、グローバルツールは `dotnet tool update --global infraspeckit --version 1.1.0` で更新する。単体版は ZIP の SHA-256 を照合後、新しいフォルダーに展開する。
- .NET Tool は .NET 10 SDK を使用する。単体版の正式対応は Ubuntu 24.04（glibc 2.39）の x64・Arm64。Windows・macOS の x64・Arm64 は参考配布で、配布用のコード署名・公証は行っていない。

## 1.0.0

2026-12-20 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/1.0.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v1.0.0)

- [CLI 1.0 系の互換性](docs/compatibility.md)を定めた。設計の検証、帳票生成、構成テスト、設計差分など9操作の引数と終了コード、判定規則、理由コード、機械向け JSON を維持する。CI の分岐には JSON と終了コードを使う。表示文言や Excel のセル位置は変わる場合がある。
- JSON Schema の参照先を構築ごとに分離し、並列実行時の競合を防いだ。保存 JSON と模擬 ARM 応答を使った回帰検査、カタログの有無による機密情報の保護、[旧版との比較](docs/distribution.md#公開版との互換性)を拡充した。
- .NET Tool は .NET 10 SDK を使用する。[単体版](docs/distribution.md#対応環境と制限)は Ubuntu 24.04（glibc 2.39）の x64・Arm64 に正式対応する。Windows・macOS の x64・Arm64 は参考配布で、配布用のコード署名・公証は行っていない。
- **0.6.0 からの移行**　設計 YAML、カタログ、保存 JSON、Azure 対応表は変換不要。判定規則と終了コードに変更はない。`dnx` は `infraspeckit@1.0.0` に更新し、グローバルツールは `dotnet tool update --global infraspeckit --version 1.0.0` を実行する。単体版は SHA-256 を照合後、新しいフォルダーに展開する。

## 0.6.0

2026-12-20 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/0.6.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.6.0)

- 既存プロジェクトの更新に向け、[互換性検査](docs/distribution.md#公開版との互換性)を拡充した。従来の 0.2.0 と 0.3.1 に加え、0.4.0 の事前検査と 0.5.0 の表示名付きテスト報告書を比較する。
- Windows、Linux、macOS の x64 と Arm64 で、同じ入力に対する .NET Tool と単体版の終了コード、判定 JSON、エビデンスを照合する。各環境で Skill の上書き拒否も検査する。
- カタログなしで機密項目の値や子キーが診断・帳票・エビデンスに残らないことと、保存 JSON と模擬 ARM 応答で判定が一致することを確認する回帰テストを追加した。
- 0.5.0 から CLI の引数、判定規則、入出力形式に変更はない。設計 YAML、カタログ、保存 JSON、Azure 対応表は変換不要。`dnx` で版を固定している場合は `infraspeckit@0.6.0` に更新する。

## 0.5.0

2026-12-20 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/0.5.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.5.0)

- [構成テスト報告書](docs/review.md)で、設計書と同じ日本語の項目名と元のパスを併記できるようにした。`test --report review.html` に `--catalog <ファイルまたはディレクトリ>` を追加する。複数の版が該当する場合は `--catalog-version` で版を指定する。
- 「要確認」から論理 ID を選ぶと判定の詳細に移動できる。設定の不一致、追加確認の失敗、リソース全体の除外を区別し、理由とリソースに関連する要件 ID を確認できる。要件全体の合否は判定しない。
- 表示名のない項目はパスで確認できる。カタログの定義や版指定に誤りがある場合は構成取得前に終了 2。API 制約と組織ルールの検査には [`validate`](docs/cli-reference.md) を使う。
- 0.4.0 の設計 YAML、カタログ、保存 JSON、Azure 対応表は変換不要。従来のコマンドをそのまま使える。表示名の有無でテストの判定、標準出力、エビデンス JSON は変わらない。

## 0.4.0

2026-12-20 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/0.4.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.4.0)

- [`preflight`](docs/cli-reference.md#構成テストの事前検査) を追加。構成テストを始める前に、設計 YAML と追加検査の式をオフラインで確認できる。未対応の式は設計内の位置とともに報告する。
- [`--snapshot`](docs/offline-test.md#保存-json-の事前検査) で保存 JSON の対象漏れ、余分な ID、重複、意図的な除外を確認できる。[`--azure`](docs/azure-test.md#対応表のオフライン検査) では認証や通信を行わず、対応表のリソース ID と API 版を設計と照合する。リソースの存在、権限、GET 応答の安全性は未確認のまま。
- `preflight` の終了 0 は指定範囲の準備完了、1 は不備または除外あり、2 は読込失敗などを示す。`--format json` では `testExecuted: false` を返す。設定値の一致を確認するには従来どおり `test` を実行する。
- 0.3.1 の設計 YAML、カタログ、保存 JSON、Azure 対応表は変換不要。既存の `validate` や `test` の前に必要に応じて事前検査を追加できる。利用者向け Skill にも事前検査の手順を追加した。

## 0.3.1

2026-12-14 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/0.3.1) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.3.1)

- [`skill install`](docs/cli-reference.md#プロジェクトに-skill-を導入する) で Codex、Claude Code、GitHub Copilot を選び、プロジェクト内に Skill とサンプルを展開できるようにした。
- 日本語の要件からパラシや HTML を作成し、インフラ単体テストを実行する手順を Skill に追加した。Azure の設計時にはエージェントが公式 ARM 定義と同じ版の取得仕様を確認する。
- .NET 10 SDK があれば、対象のフォルダーで `dnx infraspeckit@0.3.1 -- skill install` を実行して導入できる。既存の同名 Skill は上書きしない。0.3.0 からの設計 YAML やカタログの変更は不要。

## 0.3.0

2026-12-14 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/0.3.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.3.0)

- [`catalog coverage`](docs/cli-reference.md#表示名の不足を確認する) で、帳票用の日本語名が未設定の項目を型・API 版別に確認できるようにした。ひな形のままの項目も検出し、CI 用の JSON 出力と終了コードを提供する。
- [`catalog scaffold`](docs/cli-reference.md#表示カタログのひな形を生成する) で、設計から型・API 版ごとの表示項目を取り出せるようにした。未完の配列で実行エラーになるケースを構文エラー ISK101 として報告するようにした。
- [カタログ形式 1.1](docs/catalog-format.md#表示名だけで始める) で、API の型定義を用意せずに Excel・HTML 設計書とテスト仕様書に表示名を付けられるようにした。形式 1.0 も引き続き使用できる。
- 0.2.0 の設計 1.0 / 1.1 とカタログ 1.0 は変換不要。表示定義だけで始める場合は [注文受付の例](docs/distribution.md#注文受付の帳票を試す) を参照。表示名が揃っても API 未登録項目は残り、`validate --strict` は引き続きエラーを返す。旧 CLI と共用するカタログは 1.0 を維持する。

## 0.2.0

2026-12-13 · [NuGet.org](https://www.nuget.org/packages/infraspeckit/0.2.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.2.0)

- 照合キーと順序の扱いを Excel・HTML 設計書とテスト仕様書に表示するようにした。[設計差分](docs/review.md#配列の差分を確認する)では共通の照合規則を使い、規則自体の変更は `arrayMatching` として記録する。
- [`arrayMatching`](docs/specification-format.md#配列のキー照合) で指定した配列を一意の文字列キーで照合できるようにした。保存 JSON と Azure 実測で同じ規則を使う。
- [`init`](docs/cli-reference.md#初期ファイルの生成) で架空のリソースの設計 YAML と保存 JSON を生成し、CLI 単体で最初の構成テストを試せるようにした。
- 既存の設計 1.0 / 1.1 はそのまま使用できる。キー照合を使う場合は、診断・判定・エビデンスを検証する側も 0.2.0 のスキーマに更新する。[互換性の検査手順](docs/distribution.md#公開版との互換性)を参照。

## 0.1.0

2026-12-13 初回リリース · [NuGet.org](https://www.nuget.org/packages/infraspeckit/0.1.0) · [GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.1.0)

- [リリース手順](docs/release.md)と公開前のプレビューを追加。CI で検証した配布候補の SHA-256 とリリース対象を確認し、NuGet.org と GitHub Releases に個別に配布できるようにした。
- [チュートリアル](docs/tutorial.md)と [AI エージェント向け Skill](.agents/skills/use-infraspeckit/SKILL.md) を追加。ローカル入出力を共通化し、診断と追加確認の機密情報保護を強化。配布物の依存・告知照合と公開前の Git 履歴検査を拡充。
- `diff` による設計差分と、`test --report` の HTML 報告書、`--evidence` の JSON 出力を追加。機密キーに関する追加確認のパスと、機密項目の名前・値の組で値に含まれる子キーの保護を強化。
- `test --azure` による明示的な ARM GET と設計値の比較を追加。Azure CLI のログインを使用し、取得失敗を ERROR として報告。
- `test --snapshot` による保存 JSON との比較、JSONPath の存在確認、PASS・FAIL・ERROR・SKIP のテキストおよび JSON 出力を追加。
- `render --format html` で設計書、`render --format test-spec` で未実行のテスト仕様書を生成。要件対応表、管理対象、変更履歴を含むオフライン HTML に対応。
- NuGet の .NET Tool と Windows・Linux・macOS 向け単体版の生成、ランタイム告知の同梱、SHA-256 と CLI の動作検査を追加。
- 任意の `changeHistory` から日付順の変更履歴シートを生成。長文の詳細と一覧を相互にリンク。
- 設計 1.1 で複数の管理対象と参照を検証し、Excel に管理対象一覧・リソース一覧を追加。1.0 の形式も引き続き利用可能。
- `render` で検証済みの設計から Excel パラメーターシートを生成。カタログなしでの出力、日本語名、機密情報のマスキングに対応。
- validate による YAML 読み込み、基本構造の検証、テキストと JSON の診断。
- `validate --catalog` で外部 YAML カタログの定義を検査し、リソース型と API 版の照合結果、未登録パスを表示。`--catalog-version` で定義の版を指定可能。
- 設計値の型・許容値と組織ルールを検査。`--strict` で未登録項目と型・API 版の不一致をエラーとして扱う。カタログの有無にかかわらず、リソースの論理 ID 重複を拒否。
- サンプル、オフラインテスト、CI 設定と初期設計文書。
