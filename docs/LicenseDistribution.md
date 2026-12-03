# ライセンス通知とWindows配布物

更新者：Codex
最終更新日時：2026-12-03 18:06

新しいアプリに引き継ぐ通知は [ライセンスガイド](LicenseGuide.md) を参照してください。

## 更新

1. 対象RIDのpublishを実行し、出力の `QBTemplate.deps.json` と実ファイルを照合して配布対象の依存と版を確認する。
2. 各NuGetパッケージのnuspec、同梱ライセンスと通知を確認し、本文がない場合はnuspecに記録されたリポジトリ・コミットの原本を確認する。
3. `QBTemplate/Resources/license.txt` の先頭にルートの `LICENSE` と同一のQBTemplate MIT原文を1回だけ収録し、共通依存の著作権とライセンス本文、配布元の通知を更新する。同じ原本で複数パッケージをカバーする場合はまとめて記載する。
4. ランタイムやネイティブ依存の長い第三者通知は配布物内の `licenses/` に同梱する。使用版の.NET Runtime、SkiaSharp NativeAssets、HarfBuzzSharp NativeAssets、Microsoft Extensionsの公式同梱通知を使う。
5. 新規アプリのライセンスはライセンスガイドに従って先頭に追加し、QBTemplateのMIT区間と引き継ぐ依存の通知を残す。不要になった依存の通知は実際の依存を確認して整理する。

## Windows x64配布候補

[READMEの復元手順](../README.md#開発環境の準備) に従い、NuGet.orgから依存を復元します。リポジトリルートで復元・DebugとReleaseのビルド・全テストを実行する。既存ファイルと衝突しない空の出力先を用意し、次を実行する。

```powershell
dotnet publish QBTemplate/QBTemplate.csproj -c Release -r win-x64 --self-contained true --disable-build-servers -p:DebugType=None -p:DebugSymbols=false -p:ContinuousIntegrationBuild=true -p:Deterministic=true -p:EnableSourceLink=false -p:IncludeSourceRevisionInInformationalVersion=false "-p:PathMap=$((Get-Location).Path)=/_/" -o <出力先>
```

出力先のルートへリポジトリの `LICENSE` をコピーする。NuGetの実際のパッケージフォルダから、使用された `Microsoft.NETCore.App.Runtime.win-x64` の `LICENSE.TXT` と `THIRD-PARTY-NOTICES.TXT`、`SkiaSharp.NativeAssets.Win32` と `HarfBuzzSharp.NativeAssets.Win32` の `THIRD-PARTY-NOTICES.txt`、`Microsoft.Extensions.Hosting` の `THIRD-PARTY-NOTICES.TXT` を、衝突しない名前で `licenses/` にコピーする。パッケージの版はpublish結果のdeps.jsonおよび復元結果から確認する。

出力の `Resources/license.txt` とリポジトリ原本をバイト比較し、PDBを除いた全ファイルを `QBTemplate-v1.0.0-win-x64.zip` に収録する。ZIPを読み戻して破損・ファイル一覧・通知・機密情報・ローカルパスを検査し、SHA-256とサイズを記録する。Source Linkや埋込みシンボルに機密情報がないことも確認する。対象ユーザーの設定を保全できる環境で発行EXEの起動と終了を確認する。未コミットのローカル候補では、ビルド元を検証記録に記載し、成果物に基準HEADをソース版として埋め込まない。
