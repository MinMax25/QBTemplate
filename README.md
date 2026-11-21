# QBTemplate

更新者：ClaudeC
最終更新日時：2026-11-06 11:29

C#・Avaloniaアプリケーションの新規Projectを作成するための雛形。`projects\wpfapp\QBTemplate`（WPF・MahApps.Metro）のMVVM層とDIを引き継ぎ、ViewをAvalonia（Fluentテーマ）で作り直したもの。共通ライブラリとして `projects\avalonia\lib\libQBAvalonia` をProject参照する。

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

## 使用条件

ユーザーがQBTemplateを雛形として使用するよう明示した場合、指定されたProjectPathへ複写して使用する。名称やProjectカテゴリの類似だけを理由に、QBTemplateの使用や複写先を推測しない。

## 複写

- QBTemplate自体は変更しない。
- 指定されたProjectPathの末尾を新Project名として使用する。
- ソース資産と `.gitignore` を複写する。
- `.git`、`.vs`、`.claude`、`graphify-out`、`bin`、`obj` およびその他の環境固有情報・生成物は複写しない。
- コピー、名称変更、内容置換、検証を段階的に行い、前段階の結果を確認してから次へ進む。
- 本READMEは雛形の使用手順である。複写先へそのまま残さず、新Projectの目的と現在の構成を記述したProject READMEを作成する。

## 名称変更

- フォルダ名、ソリューション名、Project名、ルート名前空間、リソースファイル名、コード・設定・文書内のProject識別子を `QBTemplate` から新Project名へ変更する。
- ファイル名・フォルダ名の変更と、ファイル内容の置換を区別して確認する。
- 変更後、複写先のソース資産に意図しない `QBTemplate` の名称や識別子が残っていないことを確認する。
- 雛形であることを説明するProject README等の記述では、由来を示す名称として `QBTemplate` を使用してよい。

## Git

- QBTemplateのGit履歴は引き継がない。
- 複写と名称変更の完了後、複写先で独立したGitリポジトリを初期化する。
- 初期コミットは、ユーザーから明示的に依頼された場合のみ行う。

## 初期範囲

- QBTemplateが持つAvalonia（Fluentテーマ）、CommunityToolkit.Mvvm、DI、Navigation（ContentControlによるページ切替）、言語・リソース等の既存構成を、新Projectの初期基盤として引き継ぐ。
- 新Project固有の機能や、未確定の画面・保存形式・外部連携等は、立ち上げ作業へ推測で実装しない。
- Page1～Page5等の雛形画面は、新Project固有の画面仕様が確定するまで残してよい。

## 検証

- 新Projectのソリューションを復元・ビルドし、結果と警告数・エラー数を確認する。
- アプリを起動し、各ページの表示、ダイアログ、言語・テーマ切替が動作することを確認する。
- Project参照と依存関係が複写先から解決できることを確認する。
- 意図しない `QBTemplate` の残存、除外対象フォルダの混入、古いGit履歴の混入がないことを確認する。
- Project README、WorkのStatus、必要なhistoryを現行runtime Standardに従って作成・更新する。
