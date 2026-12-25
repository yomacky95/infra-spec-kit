# タグからのリリース

対象は `v0.2.0` のような安定版の新規タグ。タグの push で検証を開始し、検査後に NuGet.org と GitHub Releases への公開をそれぞれ承認する。PR、main へのマージ、手動実行では公開しない。[設計判断](adr/0014-tag-release.md)も参照。

## 1. リリースするコミットを決める

[マイナー版の方針](roadmap.md#今後の変更方針)に沿って、準備 PR を作る前に Milestone の利用例と完了条件を確認する。関連機能を組み合わせた一連の操作を Tool と単体版で検査し、旧版との違い、未完了の機能と繰り越す理由を記録する。個別の機能 PR のマージだけでリリースを開始しない。判定の誤りや機密保護に関わる修正は、必要に応じてパッチ版で先に公開する。

通常の機能 PR では仕様と変更内容を随時記録する。公開版を示す導入例と変更履歴の確定は、このリリース作業に含める。次の機能 PR に持ち越さない。

1. リリース準備 PR で [Directory.Build.props](../Directory.Build.props) と [同梱 README](../packaging/README.md) を対象版に合わせ、[CHANGELOG](../CHANGELOG.md) に対象版の見出し（例 `## 0.2.0（未リリース）`）を1つ用意する。リリースノートに載せる変更点と移行手順をその下にまとめる。下記の利用例も配布候補で試し、公開版の案内は直近の確認済みの版のまま main にマージする。
2. マージ後の配布対象コミットで [公開版との互換性](distribution.md#公開版との互換性)と[公開前の確認](distribution.md#公開前の確認)を実施し、下記の承認設定を確認する。1.0.0 の31件を含む6版を Tool と単体版で各137件照合し、対象 SHA、件数、差異と未確認範囲を記録する。任意で [Release](https://github.com/yomacky95/infra-spec-kit/actions/workflows/release.yml) → **Run workflow** から `main` を選び、ビルドからプレビューまで予行演習できる。
3. 配布するコミットと版の承認を得てから、タグを1つだけ push する。下記は PowerShell の例。既存のタグを移動・削除しない。

```powershell
git fetch origin main --tags
git log -1 origin/main
# 表示されたコミットが承認済みの 0.2.0 であることを確認してから実行
git tag -a v0.2.0 origin/main -m "InfraSpecKit 0.2.0"
git push origin refs/tags/v0.2.0
```

## 2. 検証が終わってから公開を承認する

[Release の実行一覧](https://github.com/yomacky95/infra-spec-kit/actions/workflows/release.yml)で、対象タグの **push** を開く。CI 実行 ID の転記や一時的な環境変数の設定は不要。

| 段階 | 確認内容 |
| --- | --- |
| check | タグ、プロジェクトの版、コミットが一致し、対象が main の履歴にある |
| build | ビルド、テスト、依存台帳、.NET Tool、6環境の [単体版検査](distribution.md#対応候補と制限) が成功した。対象コミット、実行環境、.NET 未導入での検査結果、署名・公証の状況を記録し、両 README の対応範囲と照合した |
| preview | Summary のタグ、コミット、成果物 ID、SHA-256、リリースノートが公開対象と一致する。必要に応じて Artifacts から実物を取得する |
| Review deployments | 内容が正しければ `nuget` と `github-release` のうち公開を許可する環境を選んで承認する。両方を選択できる。誤りがあれば承認しない |

承認された配布先はもう一方を待たずに処理を進める。各ジョブがタグと承認履歴、同じ実行で検証した成果物を再確認する。完了後は [NuGet.org](https://www.nuget.org/packages/infraspeckit) の版と所有者、[GitHub Releases](https://github.com/yomacky95/infra-spec-kit/releases) のリリースノートと添付9件を照合する。公開版の [導入手順](../README.md) を隔離環境で試す。

## 3. 公開直後に文書を確定する

両方の配布先で同じ版を取得できることを確認したら、次の項目をまとめて公開直後の PR に反映する。一方だけ公開された場合は状況を記録して手順4に進み、公開版の切り替えを保留する。

- [README](../README.md) の NuGet、単体版の全 ZIP、SHA256SUMS とサンプルのタグを照合する。[チュートリアル](tutorial.md) と [利用者向け Skill](../.agents/skills/use-infraspeckit/SKILL.md) も同じ版にそろえ、公開した機能の開発版表記を関連資料から外す。
- 公開された .NET Tool と単体版で、初回実行、合格と意図した不一致、帳票出力を確認する。例に記載した判定件数と終了コードも照合する。
- CHANGELOG の対象版だけから「（未リリース）」を外し、公開日、NuGet.org と GitHub Releases の版別リンクを記載する。過去の記録と旧版を使った互換性検査は維持する。
- [開発状況](development-status.md) に実行結果と未確認事項を記録し、[ロードマップ](roadmap.md) を更新する。対象 Issue の完了を確認し、承認された範囲で Milestone を閉じる。

文書更新のために公開済みのタグや配布物は変更しない。

## 4. 失敗・中断した場合

- 承認待ちの間もタグ用の検証成果物の保管は7日間。失効した成果物、別の実行の成果物は使用できない。公開前に失効した場合は元のタグ実行の全ジョブを再実行し、新しい検査結果と承認を確認する。
- 一方だけ公開されたら、先に両方の掲載状況と GitHub の下書きを確認する。元の成果物が有効で、未公開側に重複がない場合だけ、元の実行の失敗ジョブを再実行する。全ジョブの再実行や成功側の再送は避ける。承認要求が出たら同じ成果物か再確認する。
- 版や内容の誤り、部分公開後の成果物の失効は、元のタグや公開済みの版を維持し、修正を別の版としてレビューする。

## 管理者向け設定

- 両 [Environments](https://docs.github.com/en/actions/reference/workflows-and-actions/deployments-and-environments) の **Selected branches and tags** に **Tag** の `v*.*.*` を許可し、**Required reviewers** を設定する。管理者のバイパスを無効にする。承認者が実行者1人だけの場合は自己承認を許可する。既存の main 許可だけではタグ実行を承認できない。
- タグの作成権限を所有者等に限定し、移動や削除を防ぐルールを推奨する。タグに含まれるワークフロー自体も確認し、信頼できない実行は承認しない。
- [NuGet Trusted Publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing) は `yomacky95/infra-spec-kit`、`release.yml`、環境 `nuget`、対象 `infraspeckit` の版追加に限定する。`nuget` のシークレット `NUGET_USER` に NuGet.org のユーザー名を設定する。長期 API キーは不要。
