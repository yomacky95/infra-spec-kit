# セキュリティ

脆弱性の詳細を Issue・PR・Actions のログに書かないでください。Private 運用中は、アクセスを付与した管理者へ既存の非公開経路で連絡してください。報告には影響する版、OS、秘密を除いた再現手順を含めてください。

公開後の窓口は GitHub の [Report a vulnerability](https://github.com/yomacky95/infra-spec-kit/security/advisories/new) を予定しています。現在は未開設です。一般公開の判断時に、管理者が[非公開報告の設定](https://docs.github.com/en/code-security/how-tos/report-and-fix-vulnerabilities/configure-vulnerability-reporting/configure-for-a-repository)とフォームの利用可否を確認するまで配布を保留します。

サンプルには架空の識別子を使い、認証情報や実測データを添付しないでください。ファイル名、論理 ID、プロパティ名は診断に含まれます。現段階ではファイル全体をメモリに読み込むため、信頼できるサイズの入力を使用してください。環境変数の展開は行いません。

[test --azure](docs/azure-test.md) だけが Azure CLI のログインを利用して ARM GET を実行します。信頼できる端末で、対象リソースの読み取りに必要な権限に絞ってください。管理 API の応答内容は型や版によって異なります。秘密の取得を伴う API や機密データを含むリソースを指定しないでください。ローカル対応ファイルは `*.local.json` として Git 管理外に置き、受け取ったファイルを未確認のまま実測に使用しないでください。

## コミット前の確認

実環境の仕様は `*.local.yaml`、取得データは `snapshots/`、生成した報告書は `reports/` に置くと Git の対象外になります。追跡済みのファイルには .gitignore が効かないため、`git status --short --untracked-files=all` で候補を確認し、ステージ後に `git diff --cached` で実際の変更を確認してください。メールアドレス、社内のホスト名、Azure の実 ID も確認対象です。
