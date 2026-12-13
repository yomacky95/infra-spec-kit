> [!IMPORTANT]
> 現在の配布は [タグからのリリース](tag-release.md) を参照。以下は 0.1.0 の初回配布時の記録で、旧ワークフロー専用の入力や承認変数は現在使わない。

# 0.1.0 の配布手順

[0.1.0](https://github.com/yomacky95/infra-spec-kit/releases/tag/v0.1.0) は公開済み。以下は初回配布の記録を兼ねた手順で、次版では対象の版、タグ、コミットと CI 実行 ID を更新する。

[CI](../.github/workflows/ci.yml) が生成し、6 環境で検証した同じファイルを使う。[Release](../.github/workflows/release.yml) は手動専用。タグや PR のマージでは公開されない。初回は次の順で進める。

## 1. 配布せずにプレビューする

1. [Actions の CI](https://github.com/yomacky95/infra-spec-kit/actions/workflows/ci.yml) から **Run workflow** で `main` を選ぶ。手動実行した全ジョブの成功を確認し、結果 URL の `/runs/` 直後の数字を控える。PR の検証結果、push、再実行したジョブは公開に使わない。
2. [Release](https://github.com/yomacky95/infra-spec-kit/actions/workflows/release.yml) を `main` で手動実行する。`run_id` は控えた数字、`tag` は `v0.1.0`、`destination` は **preview**。この段階ではタグ、公開権限、NuGet アカウントは不要。
3. Summary でコミット、配布ファイルの SHA-256、[変更履歴](../CHANGELOG.md)から作成したリリースノートを確認する。実際の CI 成果物も取得し、[公開前の確認](distribution.md#公開前の確認)を行う。

CI 成果物の保管は1日。失効、検査失敗、対象コミットの変更時は新しい手動 CI から始める。リリース作業中は main の更新を避ける。CI から受け取るのは Tool 1件、ZIP 6件、manifest.json、SHA256SUMS。Release では展開した実行ファイルを起動しない。

## 2. 初公開前に設定する

タグの作成、各配布先への公開は所有者が対象を確認して承認する。[SECURITY.md](../SECURITY.md) の非公開報告リンク、README の公開状況、署名・公証、サポートを表明する環境、バージョン、同梱文書を確認する。変更をマージしたら改めて手順1を実施する。

- GitHub の [Environments](https://docs.github.com/en/actions/how-tos/deploy/configure-and-manage-deployments/manage-environments) に `nuget` と `github-release` を用意。両方で **Selected branches and tags** を選び、ブランチ `main` だけを追加する。ワークフローは main から実行してタグの一致を検査する。main、ワークフロー変更、バージョンタグも保護する。
- 各環境の **Required reviewers** に承認者を設定する。実行者が唯一の承認者の場合、**Prevent self-review** を有効にすると自身で開始した配布を承認できない。別の承認者を用意できる場合は実行と承認を分ける。
- NuGet.org の [Trusted Publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing) に下表を設定する。
- `nuget` 環境のシークレット `NUGET_USER` に NuGet.org のユーザー名を設定する。メールアドレス、パスワード、長期 API キーは使わない。[NuGet/login](https://github.com/NuGet/login) が短期キーを取得し、[NuGet 7.6 以降](https://learn.microsoft.com/en-us/nuget/nuget-org/publish-a-package)の環境変数で push に渡す。

| 項目 | 設定 |
| --- | --- |
| GitHub 所有者 | `yomacky95` |
| リポジトリ | `infra-spec-kit` |
| ワークフロー | `release.yml` |
| 環境 | `nuget` |
| パッケージ | `infraspeckit` に限定。初回は新規作成を許可し、以後は既存パッケージの版追加に絞る |

NuGet.org の ID については、[登録済みバージョン](https://api.nuget.org/v3-flatcontainer/infraspeckit/index.json) の検索で 404 が返っても取得の保証はない。公開直前に所有者を再確認し、競合時は停止する。

## 3. 配布先ごとに実行する

1. 承認されたコミットに `v0.1.0` タグを作成し、リモートのタグとコミットを確認。タグは移動しない。
2. 承認した Environment **だけ**に変数 `APPROVED_RUN_ID` を設定する。値はプレビューで確認した CI の実行 ID。リポジトリ・組織の共通変数には置かない。
3. 手順1と同じ入力で Release を実行し、`destination` に `nuget` または `github` を選ぶ。対応する Environment で内容を確認して承認する。成功・失敗にかかわらず実行が終わったら変数を削除する。
4. NuGet.org は掲載された版と所有者を確認後、[インストール手順](../README.md#インストール)を隔離環境で試す。GitHub Releases は添付9件と検査済みのハッシュを突き合わせる。両方に公開する場合は同じ CI の実行 ID で個別に手順2〜4を行う。

配布先の一方だけ成功した場合は、成功済みの送信を繰り返さない。NuGet の同一バージョンの再送、既存 Release の上書き、タグの付け替えは行わない。GitHub 上で一部だけアップロードされた場合は、[下書きの状態](https://cli.github.com/manual/gh_release_create)とファイルを確認する。失効後に再ビルドしたファイルは別候補として扱い、既に配布したハッシュと混同しない。
