# QBTemplate

更新者：Antigravity
最終更新日時：2026-11-26 16:43

[![.NET](https://img.shields.io/badge/.NET-10.0-blueviolet)](https://dotnet.microsoft.com/)
[![Avalonia UI](https://img.shields.io/badge/Avalonia%20UI-12.1.6-purple)](https://avaloniaui.net/)
[![CommunityToolkit.Mvvm](https://img.shields.io/badge/MVVM%20Toolkit-8.4.2-orange)](https://github.com/CommunityToolkit/dotnet)

C#・Avaloniaアプリケーションの新規Projectを作成するための雛形です。Avalonia（Fluentテーマ）、CommunityToolkit.Mvvm、DIを採用し、ページ遷移、設定管理、多言語対応などの共通機能を備えています。共通ライブラリとして `libQBAvalonia` をProject参照します。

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
cd QBTemplate
dotnet test -c Debug
dotnet test -c Release
```

Privateリポジトリのcloneには、それぞれへのアクセス権とGitHub認証が必要です。ProjectReferenceはパッケージの配布・復元方法が確定するまで維持しています。ローカルで作成される `Setting.toml` や認証情報はコミットしないでください。

テストは xUnit.net v3 を使用します。リポジトリルートの global.json が dotnet test のランナーを Microsoft.Testing.Platform に設定するため、上記のように QBTemplate ディレクトリ内で実行してください。Visual Studio では QBTemplate.sln を開いてテスト エクスプローラーから実行できます。

## 主な特徴

- Avalonia(Fluentテーマ)とCommunityToolkit.Mvvmによる、MVVM構成のデスクトップアプリの雛形です。
- サイドバーによるページ切り替えと、ページごとの表示状態の保持に対応しています。
- 内蔵2言語(`en-US`・`ja-JP`)と、再ビルド不要の外部言語パックに対応しています。再起動なしで言語を切り替えられます。
- TOMLによる設定の保存と、設定ファイルの異常時の保護（バックアップ・起動継続/中止の判断・通知）に対応しています。

## UIサンプル

| ページ | 確認できる操作 |
|---|---|
| Text Input | 必須入力の検証（クリアボタン付きTextBox）、複数行テキスト、範囲付きの数値入力 |
| Selection | ComboBox（クリアボタン付き）、FlyoutColorPicker、CheckBox、RadioButton、SliderのBinding |
| Buttons | ToggleButtonと、実行条件付きのRelayCommand |
| Collections | ListBox、DataGridの選択・編集・ソート・フィルター（クリアボタン付き）・グループ化・件数ステータスバー |
| Layout | GridSplitter、Expander、TabControl、ScrollViewer |
| Dialogs | メッセージ、カスタム、3ボタン、ファイル・フォルダーのダイアログ |
| Progress | インライン、Overlay、Modalの進捗とキャンセル |
| Settings | 起動ページ、テーマ、アクセントカラー、言語 |

## ドキュメント

| 文書 | 内容 |
|---|---|
| [docs/Overview.md](docs/Overview.md) | プロジェクト全体の機能、動作環境、共通ライブラリとの責務分担 |
| [docs/Architecture.md](docs/Architecture.md) | 全体構成、責務分担、DI、起動と終了の流れ、共通ライブラリとの関係 |
| [docs/Navigation.md](docs/Navigation.md) | ページ遷移、DI属性、PageCacheMode、2リージョン構成(Visual Treeキャッシュ)、ページの寿命 |
| [docs/Localization.md](docs/Localization.md) | 内蔵言語、外部言語パック、動的言語切り替え、起動時の言語の扱い |
| [docs/Settings.md](docs/Settings.md) | 設定の保存先とTOML、読み込み時の異常処理、バックアップ、保存 |

共通ライブラリ側の仕様は [libQBAvalonia](https://github.com/MinMax25/libQBAvalonia) の `docs/` にあります。外部言語パックの配置方法は [QBTemplate/Languages/README.md](QBTemplate/Languages/README.md) も参照してください。

## AI Agentへの依頼例

以下は、Codex・Claude Code・AntigravityなどのAI開発AgentにQBTemplateを使って新規アプリの土台を作成させる場合のプロンプト例です。**実際の依頼では、テンプレートの配置場所と新Projectの絶対パス、アプリの目的を具体的な値に置き換えてください。** この例だけを根拠に複写先や実装する機能を推測させないでください。

```text
QBTemplate（C# / Avalonia）を雛形として、新しいアプリのProjectを作成してください。

テンプレート: C:\workspace\QBTemplate
新Projectの保存先（ProjectPath）: C:\workspace\MyNewApp
アプリの目的: （ここに新しいアプリの目的を記入）

作業前にQBTemplateのREADME.mdとdocs/を確認し、複写・名称変更・初期範囲・検証のルールに従ってください。

要件:
- QBTemplate本体は変更せず、指定したProjectPathに独立した新Projectを作成する。
- ProjectPathの末尾をProject名として使い、ソリューション・Project・名前空間・関連する識別子を適切に変更する。
- 共通ライブラリlibQBAvaloniaへの参照を、新しい配置先から解決できるようにする。勝手に別実装へ置き換えない。
- QBTemplateの開発用tests/や.git・bin・obj等の不要な資産はコピーしない。新Project用テストは必要な場合に別途設計する。
- 7つのデモページはデモ用。新アプリの画面が明確な場合は、不要なView・ViewModel・DI/ナビゲーション登録・関連リソースを削除する。画面が未確定なら一時的な保持を明示し、完成した機能として扱わない。
- 新アプリ固有の機能は、指定された要件の範囲で実装する。未指定の機能や仕様は推測して追加しない。
- 新ProjectのREADMEを、そのアプリの目的と実際の構成に合わせて作成する。テンプレートのREADMEをそのまま残さない。
- restore/buildを実行し、可能な範囲で起動・画面切り替え・設定・言語切り替え等を確認する。
- コピー対象・名称変更・サンプル削除・依存関係・検証結果を最後に報告する。
- Gitの初期化はREADMEのルールに従う。コミット・pushは明示的な依頼なしに行わない。

作業は複写 → 名称変更 → 不要なサンプル整理 → 検証の順に進めてください。
```

> **補足:** 画面の仕様がまだない段階では、デモ画面の削除を急いでナビゲーション機構まで壊さないようにしてください。一方、画面が確定した後は「テストが参照している」という理由で不要なデモ画面を残さないことが重要です。

## 使用条件

ユーザーがQBTemplateを雛形として使用するよう明示した場合、指定されたProjectPathへ複写して使用します。名称やProjectカテゴリの類似だけを理由に、QBTemplateの使用や複写先を推測しません。

## 複写

- QBTemplate自体は変更しません。
- 指定されたProjectPathの末尾を新Project名として使用します。
- ソース資産と `.gitignore` を複写します。QBTemplateのテストランナー専用の `global.json` は複写しません。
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
- 7つのデモページの雛形画面・ViewModel・関連する登録やリソースは、動作説明用のサンプルです。新Project固有の画面に置き換える際は不要なサンプルを削除し、ShellViewModelのメニュー、Models/Pages.cs、ApplicationHostServiceの起動ページ対応表を更新し、AppSettingsとSettingServiceの既定値を残すページに揃えます。関連リソースとマニュアルも更新します。
- 初期段階で必要な画面が未確定の場合に限り、サンプル画面を一時的に残せます。ただし、QBTemplateのテストやサンプルへの依存を理由に、不要な画面を恒久的に残しません。

## 検証

- 新Projectのソリューションを復元・ビルドし、結果と警告数・エラー数を確認します。
- アプリを起動し、各ページの表示、ダイアログ、言語・テーマ切替が動作することを確認します。
- Project参照と依存関係が複写先から解決できることを確認します。
- 意図しない `QBTemplate` の残存、`tests/` を含む除外対象フォルダの混入、古いGit履歴の混入がないことを確認します。
- 不要となった7つのデモページのサンプル画面・ViewModel・登録・参照が、新Projectに残っていないことを確認します。
- Project README、WorkのStatus、必要なhistoryを現行runtime Standardに従って作成・更新します。
