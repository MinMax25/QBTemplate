# QBTemplate

[![.NET](https://img.shields.io/badge/.NET-10.0-blueviolet)](https://dotnet.microsoft.com/)
[![Avalonia UI](https://img.shields.io/badge/Avalonia%20UI-12.1.6-purple)](https://avaloniaui.net/)
[![CommunityToolkit.Mvvm](https://img.shields.io/badge/MVVM%20Toolkit-8.4.2-orange)](https://github.com/CommunityToolkit/dotnet)

C#・Avaloniaアプリケーションの新規Projectを作成するための雛形です。`projects\wpfapp\QBTemplate`（WPF・MahApps.Metro）のMVVM層とDIを引き継ぎ、ViewをAvalonia（Fluentテーマ）で作り直したものです。共通ライブラリとして `projects\avalonia\lib\libQBAvalonia` をProject参照します。

## 開発環境の準備

.NET 10 SDKが必要です。アプリと共通ライブラリは別のPrivateリポジトリです。NuGet配布方式が決まるまでは、ProjectReferenceを解決できるよう、同じ親ディレクトリから次の配置でそれぞれcloneしてください。Git submoduleは使用しません。

```text
workspace/
├── QBTemplate/                  # MinMax25/QBTemplate
└── lib/
    └── libQBAvalonia/           # MinMax25/libQBAvalonia
```

```sh
git clone https://github.com/MinMax25/QBTemplate.git QBTemplate
mkdir -p lib
git clone https://github.com/MinMax25/libQBAvalonia.git lib/libQBAvalonia
dotnet restore QBTemplate/QBTemplate.sln
dotnet build QBTemplate/QBTemplate.sln -c Debug
dotnet build QBTemplate/QBTemplate.sln -c Release
dotnet test QBTemplate/QBTemplate.sln -c Debug
```

Privateリポジトリのcloneには、それぞれへのアクセス権とGitHub認証が必要です。ProjectReferenceはパッケージの配布・復元方法が確定するまで維持しています。ローカルで作成される `Setting.toml` や認証情報はコミットしないでください。

## 主な特徴

- Avalonia(Fluentテーマ)とCommunityToolkit.Mvvmによる、MVVM構成のデスクトップアプリの雛形です。
- サイドバーによるページ切り替えと、ページごとの表示状態の保持に対応しています。
- 内蔵2言語(`en-US`・`ja-JP`)と、再ビルド不要の外部言語パックに対応しています。再起動なしで言語を切り替えられます。
- TOMLによる設定の保存と、設定ファイルの異常時の保護（バックアップ・起動継続/中止の判断・通知）に対応しています。

## ドキュメント

| 文書 | 内容 |
|---|---|
| [docs/Overview.md](docs/Overview.md) | プロジェクト全体の機能、動作環境、共通ライブラリとの責務分担 |
| [docs/Architecture.md](docs/Architecture.md) | 全体構成、責務分担、DI、起動と終了の流れ、共通ライブラリとの関係 |
| [docs/Navigation.md](docs/Navigation.md) | ページ遷移、DI属性、PageCacheMode、2リージョン構成(Visual Treeキャッシュ)、ページの寿命 |
| [docs/Localization.md](docs/Localization.md) | 内蔵言語、外部言語パック、動的言語切り替え、起動時の言語の扱い |
| [docs/Settings.md](docs/Settings.md) | 設定の保存先とTOML、読み込み時の異常処理、バックアップ、保存 |

共通ライブラリ側の仕様は [libQBAvalonia](https://github.com/MinMax25/libQBAvalonia) の `docs/` にあります。外部言語パックの配置方法は [QBTemplate/Languages/README.md](QBTemplate/Languages/README.md) も参照してください。

## 使用条件

ユーザーがQBTemplateを雛形として使用するよう明示した場合、指定されたProjectPathへ複写して使用します。名称やProjectカテゴリの類似だけを理由に、QBTemplateの使用や複写先を推測しません。

## 複写

- QBTemplate自体は変更しません。
- 指定されたProjectPathの末尾を新Project名として使用します。
- ソース資産と `.gitignore` を複写します。
- `.git`、`.vs`、`.claude`、`graphify-out`、`bin`、`obj` およびその他の環境固有情報・生成物は複写しません。
- `tests/` 以下のQBTemplate開発・保守用テストプロジェクトは複写しません。新Projectのテストは、必要に応じて新Projectの仕様に合わせて別途作成します。
- コピー、名称変更、内容置換、検証を段階的に行い、前段階の結果を確認してから次へ進みます。
- 本READMEは雛形の使用手順です。複写先へそのまま残さず、新Projectの目的と現在の構成を記述したProject READMEを作成します。

## 名称変更

- フォルダ名、ソリューション名、Project名、ルート名前空間、リソースファイル名、コード・設定・文書内のProject識別子を `QBTemplate` から新Project名へ変更します。
- ファイル名・フォルダ名の変更と、ファイル内容の置換を区別して確認します。
- 変更後、複写先のソース資産に意図しない `QBTemplate` の名称や識別子が残っていないことを確認します。
- 雛形であることを説明するProject README等の記述では、由来を示す名称として `QBTemplate` を使用できます。

## Git

- QBTemplateのGit履歴は引き継ぎません。
- 複写と名称変更の完了後、複写先で独立したGitリポジトリを初期化します。
- 初期コミットは、ユーザーから明示的に依頼された場合のみ行います。

## 初期範囲

- QBTemplateが持つAvalonia（Fluentテーマ）、CommunityToolkit.Mvvm、DI、Navigation（2つの表示領域によるページ切替）、言語・リソース等の既存構成を、新Projectの初期基盤として引き継ぎます。
- 新Project固有の機能や、未確定の画面・保存形式・外部連携等は、立ち上げ作業へ推測で実装しません。
- Page1～Page5等の雛形画面・ViewModel・関連する登録やリソースは、動作説明用のサンプルです。新Project固有の画面に置き換える際は不要なサンプルを削除し、参照やナビゲーション登録も整理します。
- 初期段階で必要な画面が未確定の場合に限り、サンプル画面を一時的に残せます。ただし、QBTemplateのテストやサンプルへの依存を理由に、不要な画面を恒久的に残しません。

## 検証

- 新Projectのソリューションを復元・ビルドし、結果と警告数・エラー数を確認します。
- アプリを起動し、各ページの表示、ダイアログ、言語・テーマ切替が動作することを確認します。
- Project参照と依存関係が複写先から解決できることを確認します。
- 意図しない `QBTemplate` の残存、`tests/` を含む除外対象フォルダの混入、古いGit履歴の混入がないことを確認します。
- 不要となったPage1～Page5等のサンプル画面・ViewModel・登録・参照が、新Projectに残っていないことを確認します。
- Project README、WorkのStatus、必要なhistoryを現行runtime Standardに従って作成・更新します。
