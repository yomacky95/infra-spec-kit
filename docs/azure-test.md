# Azure のリソースを読み取り専用で検査する

`test --azure` は明示した Azure Resource Manager（ARM）のリソースを1件ずつ GET し、[保存 JSON と同じ規則](offline-test.md)で判定する。取得先と API 版は利用者が指定する。自動探索や応答ファイルの作成は行わない。

## 対応表のオフライン検査

開発版の [`preflight --azure`](cli-reference.md#構成テストの事前検査) は、設計 YAML とローカルの対応表を照合する。Azure CLI やログインは不要。認証、通信、設定値の比較は行わない。リポジトリのルートで次のコマンドを実行できる。

```sh
dotnet run --project src/InfraSpecKit.Cli -- preflight samples/storage.yaml --azure samples/offline/storage.bindings.json --format json
```

[同梱の対応表](../samples/offline/storage.bindings.json)は架空の ID を使った事前検査専用の例。実測には使用しない。手元の設計と照合するときは、2つのパスを自分の YAML と対応ファイルに置き換える。

```json
{
  "status": "ready",
  "assertionsChecked": 1,
  "diagnostics": [],
  "scope": "azure",
  "testExecuted": false,
  "notChecked": ["resourceExistence", "permissions", "getResponseSafety"]
}
```

終了 0 は、設計と対応表が[送信前の照合](#送信前の照合)に通ったことを示す。リソースの存在、読み取り権限、GET 応答に秘密が含まれないことは未確認。API 版は形式と設計との一致を調べる。実際に利用できる版かどうかは判定しない。

不備があれば終了 1。例えば、対応表のコピーで API 版を `2025-08-02` に変えると `apiVersionMismatch` と `/resources/0` が返る。添字は設計の記載順で 0 始まり。ファイルの読込失敗や引数エラーは終了 2 になる。

| 診断コード | 確認する箇所 |
| --- | --- |
| `invalidJson` / `duplicateKey` | JSON の構文、Unicode、入れ子を含む重複キー |
| `invalidBindings` / `invalidBinding` | ルートの `resources` オブジェクトと各要素の `resourceId`・`apiVersion` |
| `missingBinding` / `unexpectedBinding` | 設計と対応表の論理 ID の過不足、大文字小文字 |
| `unsupportedProvider` / `invalidLogicalId` | Azure 以外の対象の混在、論理 ID への ARM ID の混入 |
| `invalidApiVersion` / `apiVersionMismatch` | 設計の API 版の日付・形式と対応表との一致 |
| `invalidResourceId` / `duplicateResourceId` / `restrictedType` | ARM ID の形式、子リソース、重複割り当て、禁止対象 |
| `resourceTypeMismatch` / `nameMismatch` / `resourceGroupMismatch` | 型、名前、リソースグループ |
| `invalidSubscription` / `subscriptionMismatch` / `placeholderConflict` | ゼロ GUID、設計との不一致、同じプレースホルダーへの異なる GUID の指定 |

設計の基本検証に失敗した場合は照合に進まない。照合では設計順に各対象の最初の不備を示す。対応表だけにある ID はまとめて `unexpectedBinding` とし、設計上の位置がない診断の `path` は `null` になる。実 ID や URL は表示しない。

## 事前準備

1. 実測する端末に [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli) を用意し、[読み取り権限のあるアカウントでログイン](https://learn.microsoft.com/cli/azure/authenticate-azure-cli-interactively)する。対象のテナントを確認し、必要なリソースの読み取りに絞った権限を使う。認証には [AzureCliCredential](https://learn.microsoft.com/dotnet/api/azure.identity.azureclicredential) だけを使う。単体実行版でも実測時には Azure CLI が必要。
2. 選択した型・API 版の GET が秘密を返さないことを公式仕様で確認する。機密データを含む構成やタグを持つリソースは対象にしない。確認できない場合は[匿名化した保存データ](offline-test.md)を使う。
3. [設計 YAML](../samples/storage.yaml) を `design.local.yaml` にコピーし、実際のリソース名、所属、設計値を記入する。論理 ID は設計内の短い参照名を使い、実 ID は転記しない。
4. [対応ファイル](../schemas/azure-bindings.schema.json)を UTF-8 の `azure.local.json` として作成する。下記のゼロ GUID は送信前に拒否されるので、自分のサブスクリプション ID に置き換える。例の名前とグループも設計に合わせる。

```json
{
  "resources": {
    "storage-main": {
      "resourceId": "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg-sample-prod/providers/Microsoft.Storage/storageAccounts/stsampleprod001",
      "apiVersion": "2025-08-01"
    }
  }
}
```

```sh
infraspeckit validate design.local.yaml
infraspeckit test design.local.yaml --azure azure.local.json --format json
```

`--format` を省くとテキストを出力する。設計ファイルや対応ファイルを Git に含めない。通常の開発・自動テストでは Azure にログインする必要はない。

## 送信前の照合

- `resources` のキーは全リソースの論理 ID と大文字小文字まで一致させる。不足、余分なキー、重複、同じ実 ID への二重割り当てを認めない。除外と混在プロバイダーは実測モードでは扱わない。
- 設計 1.0 は `target`、1.1 は各リソースの参照先の `scope` を使う。型、名前、リソースグループを大文字小文字を区別せず照合する。サブスクリプションは GUID の一致を確認する。`${AZURE_SUBSCRIPTION_ID}` のような変数形式は対応ファイルの GUID に結び付ける。同じ記号への複数の GUID は拒否し、環境変数は読み取らない。
- API 版は `YYYY-MM-DD` または `YYYY-MM-DD-preview`。対応ファイルと YAML で完全一致が必要。自動選択や別版への切り替えはしない。
- Azure パブリッククラウドのリソースグループ直下の `Microsoft.<名前空間>/<型>` に限定する。構文の範囲は[スキーマ](../schemas/azure-bindings.schema.json)を参照。子リソース、拡張リソース、操作用パス、秘密取得を示す型名、URL、クエリ、エンコードした区切り文字は受け付けない。型名検査だけで任意の応答内容の安全性を保証することはできない。
- 照合に失敗した場合は全件の取得を開始しない。照合後の認証と通信は `test --azure` でのみ行う。`https://management.azure.com` に対して YAML 順に GET を送る。クエリは `api-version` のみ。リダイレクトを追わず、再試行やトークンの自動更新は行わない。認証と各リクエストの上限はそれぞれ30秒、応答は1件8 MiB まで。

## 結果の見方

結果の形式と終了コードは [test](cli-reference.md#構成テスト) 共通。リソース取得の失敗は ERROR（終了 2）として記録し、他のリソースの検査を続ける。設定の不一致は FAIL（終了 1）。論理 ID、項目パス、判定、理由を確認できる。トークン、対応ファイルの ARM ID、応答本文、実測値、例外本文は結果に含めない。

| 理由 | 確認する内容 |
| --- | --- |
| invalidBindings | ID、API 版、所属、重複、JSON 形式 |
| authenticationFailed | Azure CLI の導入、ログイン状態、テナント |
| accessDenied | 401 または 403。認証と読み取り権限 |
| resourceNotFound | 404。リソース ID と API 版 |
| throttled | 429。時間を置いてから再検査 |
| collectionTimeout / collectionFailed | 通信時間、応答サイズ、リダイレクト、その他の HTTP エラー |
| invalidResponse | JSON の破損や重複キー、エラー本文、応答の id が要求した ID と異なる場合 |

[Storage Account の GET](https://learn.microsoft.com/rest/api/storagerp/storage-accounts/get-properties?view=rest-storagerp-2025-08-01) と [仮想ネットワークの GET](https://learn.microsoft.com/rest/api/virtualnetwork/virtual-networks/get?view=rest-virtualnetwork-2026-03-01) は同じ取得処理のモックテストに使用している。実環境での疎通確認は Storage Account 1件に限る。同じ実測から [HTML 報告書と JSON エビデンス](review.md) を生成する場合は `--report` と `--evidence` を指定する。
