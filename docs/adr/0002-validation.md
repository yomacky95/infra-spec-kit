# ADR 0002 — YAML イベントと JSON Schema

採用。2026-12-12

辞書への直接変換では重複や引用の有無、行位置が失われ得る。YamlDotNet のイベントから制限付きの JSON 値と位置を作り、[Draft 2020-12](https://json-schema.org/draft/2020-12/json-schema-validation) で検証する。暗黙変換と参照展開を制限する代わりに、全 YAML 機能には対応しない。診断契約をライブラリのエラー文面から独立させる。

NuGet の配布物でライセンスを確認した。[JsonSchema.Net 8.0.5](https://www.nuget.org/packages/JsonSchema.Net/8.0.5) と対応する JsonPointer.Net 6.0.1、Json.More.Net 2.2.0 は MIT。[上流の説明](https://github.com/json-everything/json-everything)と 9.7.2 のパッケージに独自の利用条件があるため、自動的なメジャー更新は避ける。旧版の保守状況と脆弱性は継続確認する。YamlDotNet と System.CommandLine は MIT、xUnit は Apache-2.0。公開前に推移的依存を含めて再点検する。
