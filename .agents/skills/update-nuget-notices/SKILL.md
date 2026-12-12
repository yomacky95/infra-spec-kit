---
name: update-nuget-notices
description: InfraSpecKit で NuGet 依存を追加・更新・削除したとき、または依存ライセンスを監査するときに、推移的依存とテスト依存を含めて台帳と第三者告知を同期・検証する。Dependabot の変更や対象フレームワーク変更による依存の差分にも対応する。
---

# InfraSpecKit の NuGet 依存と第三者告知

リポジトリのルートで実行する。監査のみの依頼では検査結果を報告し、ファイルを書き換えない。

1. [依存台帳](../../../docs/dependencies.md) と [第三者告知](../../../THIRD-PARTY-NOTICES.md) を読む。変更前の状態も確認し、利用者が編集中の記述を残す。
2. `dotnet restore` を実行し、`dotnet package list --include-transitive --no-restore` で対象を照合する。直接依存の版指定は Directory.Packages.props に集約する。解決結果の差分は全プロジェクト、全対象フレームワークで確認する。
3. 変更された ID と版ごとに、復元済みの .nuspec の license、copyright、repository と同梱の LICENSE・NOTICE 類を確認する。欠けている表示は配布元が示すコミットまたはタグで照合する。上流の最新ブランチだけで判断しない。[JsonSchema.Net の版選定](../../../docs/adr/0002-validation.md) に注意する。条件不明や変更時は根拠と影響を説明し、解消するまで採用済みとして扱わない。
4. [同期スクリプト](../../../scripts/Sync-DependencyDocs.ps1) の `$reviewed` に新しい ID の告知節と用途を登録し、第三者告知に帰属・原文・出典を記載する。新しいライセンス式やファイル形式は条件を確認し、必要な検査と条文を追加する。バージョンだけの変更でも追加の著作権者、コミット固定リンク、例外条項を確認する。削除時は全プロジェクトから消えた ID と未使用の節だけを除き、共有されている表示は残す。
5. `pwsh -File scripts/Sync-DependencyDocs.ps1 -Write` で両方の表を生成し、手動部分も含む差分を確認する。表の直接編集やチェックの無効化でエラーを回避しない。
6. `pwsh -File scripts/Sync-DependencyDocs.ps1`、`dotnet package list --vulnerable --include-transitive --no-restore`、ビルドとテストを実行する。解決版とライセンスの変更、配布時の注意点、未確認事項をまとめる。バイナリ配布時は成果物と同梱ランタイムに必要な追加告知も確認する。
