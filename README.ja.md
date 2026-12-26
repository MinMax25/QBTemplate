# QBTemplate

[English](README.md) | **日本語**

[![.NET](https://img.shields.io/badge/.NET-10.0-blueviolet)](https://dotnet.microsoft.com/)
[![Avalonia UI](https://img.shields.io/badge/Avalonia%20UI-12.2.1-purple)](https://avaloniaui.net/)
[![CommunityToolkit.Mvvm 8.4.2](https://img.shields.io/badge/CommunityToolkit.Mvvm-8.4.2-orange)](https://www.nuget.org/packages/CommunityToolkit.Mvvm/8.4.2)
[![libQBAvalonia 2.0.0](https://img.shields.io/badge/libQBAvalonia-2.0.0-slateblue)](https://www.nuget.org/packages/libQBAvalonia/2.0.0)

C#・Avaloniaアプリケーションの新規Projectを作成するための雛形です。Avalonia（Fluentテーマ）、CommunityToolkit.Mvvm、DIを採用し、ページ遷移、設定管理、多言語対応などの共通機能を備えています。共通ライブラリには `libQBAvalonia` の NuGet パッケージ 2.0.0 を使用します。

<img width="1302" height="832" alt="QBTemplateのText Input画面" src="docs/images/QBTemplate.webp" />

## 対応OSと検証状況

- **Windows（`win-x64`）が主対象**です。Linux（`linux-x64`）と macOS（`osx-arm64`）は**実験的・参考対応**で、全環境での正常動作は保証しません。
- Linux の実機確認は、Ubuntu 24.04.5 LTS（x86_64、VMware 上の仮想マシン、GNOME・Wayland、`ja_JP.UTF-8`）で、**画面表示倍率 100%** において、起動、表示言語・外観の切替、共通ダイアログ、日本語の表示と入力、マニュアルの表示、設定の保持、単一起動、正常終了、および設定ファイルの不正・読取拒否・保存失敗などの障害時の通知を確認した範囲に限ります。SSH 接続からの二重起動と、画面表示倍率 150% は未確認です。他のディストリビューション・版・表示環境・フォント構成は未確認で、候補フォントがない環境や 2 番目以降の候補が選ばれる環境も実機では未確認です。
- **画面表示倍率 100% での使用を前提**とします。それ以外では、画面の見切れや操作上の制限が生じる場合があります。この前提は QBTemplate の画面設計・使用条件であり、`libQBAvalonia` 全体の制約ではありません。実機（Linux）では、200% の表示で、ウィンドウの高さを調整しても、ナビゲーション下部の設定ページに到達できない場合があることを確認しています（原因は未確定）。
- 100% の表示でも、Linux の日本語表示では、選択ページの「オプションの詳細」ラベルが固定幅のため一部見切れる軽微な表示の問題を確認しています（原因は未確定。QBTemplate の固定幅レイアウトに起因する可能性があり、今後の改善課題です）。上記の 200% での制限とは別の事象です。
- macOS は実機未検証です。CI（Linux・macOS を含む 3 OS）の成功は、実画面での動作確認を意味しません。
- Linux では、起動時に既定フォントを選びます（[`LinuxDefaultFont.cs`](QBTemplate/Utilities/LinuxDefaultFont.cs)）。fontconfig の既定の一致が Type 1 などの OpenType/TrueType でないフォントに当たると、Avalonia 12.2.x が既定フォントを解決できず起動に失敗する場合があるためです。`Noto Sans`、`DejaVu Sans`、`Liberation Sans` の順に、実在し（ファミリ名が一致し）、SFNT の必要条件（テーブルと cmap がある）を満たすものを `FontManagerOptions.DefaultFamilyName` に指定します（必要条件の確認であり、起動の成功を保証するものではありません。候補はアプリ側で変更できます）。適切な候補がない環境では何も指定せず、Avalonia の既定に従い、診断を `Trace` に出力します。この場合の起動の成否は保証しません。利用者にシステムの変更（フォントの追加・削除など）は求めません。

## 開発環境の準備

対象フレームワークは .NET 10（`net10.0`）です。.NET 10 をビルドできる SDK と、依存パッケージを取得できる NuGet ソースが必要です。CI は SDK 10.0.404 を使用しています。

QBTemplate リポジトリを clone し、そのルートで実行します。共通ライブラリ `libQBAvalonia 2.0.0` はNuGet.orgから復元します。

```powershell
git clone https://github.com/MinMax25/QBTemplate.git
cd QBTemplate
dotnet restore QBTemplate.sln
dotnet build QBTemplate.sln -c Debug --no-restore
dotnet build QBTemplate.sln -c Release --no-restore
dotnet test --solution QBTemplate.sln -c Debug --no-build
dotnet test --solution QBTemplate.sln -c Release --no-build
```

clone にアクセス権が必要な場合は、QBTemplate リポジトリへのアクセス権と GitHub 認証を用意してください。ローカルの `Setting.toml` や認証情報はコミットしないでください。

テストは xUnit.net v3 を使用します。ルートの `global.json` が `dotnet test` のランナーを Microsoft.Testing.Platform に設定するため、上記のコマンドはリポジトリのルートで実行してください。Visual Studio では `QBTemplate.sln` を開き、テスト エクスプローラーから実行できます。

設定項目を変更する場合だけ、生成ツールのためにPython 3.11以上が必要です（ビルド・テスト・実行には不要）。項目は `QBTemplate/Models/SettingDefinitions.toml` に定義し、リポジトリのルートで次を実行して `*.g.cs` を生成します。詳細は [docs/Settings.md](docs/Settings.md) を参照してください。

```sh
python tools/settings/generate_settings.py
python tools/settings/generate_settings.py --check
```

## 主な特徴

- Avalonia(Fluentテーマ)とCommunityToolkit.Mvvmによる、MVVM構成のデスクトップアプリの雛形です。
- サイドバーによるページ切り替えと、ページごとの表示状態の保持に対応しています。
- 内蔵2言語(`en-US`・`ja-JP`)と、再ビルド不要の外部言語パックに対応しています。再起動なしで言語を切り替えられます。正式サポートは内蔵2言語で、同梱の7言語は翻訳品質と完全性を保証しないサンプルです（不足は英語表示）。翻訳の検査は `python tools/localization/localization.py check` です。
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
| [docs/Overview.md](docs/Overview.md) | プロジェクト全体の機能、動作環境、テスト 4 層モデル、共通ライブラリとの責務分担 |
| [docs/Architecture.md](docs/Architecture.md) | 全体構成、責務分担、DI、起動と終了の流れ、単一起動設計、共通ライブラリとの関係 |
| [docs/Icons.md](docs/Icons.md) | アプリのアイコンを設計・登録・検証する手順 |
| [docs/LicenseGuide.md](docs/LicenseGuide.md) | 雛形のライセンス、About表示と配布時の通知 |
| [docs/Navigation.md](docs/Navigation.md) | ページ遷移、DI属性、PageCacheMode、2リージョン構成(Visual Treeキャッシュ)、ページの寿命 |
| [docs/Localization.md](docs/Localization.md) | 内蔵言語、外部言語パック、動的言語切り替え、起動時の言語の扱い |
| [docs/Settings.md](docs/Settings.md) | 設定の保存先とTOML、読み込み時の異常処理、バックアップ、保存 |
| [docs/RealMachineTestTemplate.md](docs/RealMachineTestTemplate.md) | 3 OS 実機 GUI スモークおよび第 4 層外部連携テストの検証記録テンプレート |

共通ライブラリの導入には [libQBAvaloniaの導入手順](#開発環境の準備) を参照してください。仕様とテストガイドは [libQBAvaloniaリポジトリ](https://github.com/MinMax25/libQBAvalonia) の `docs/`（テストの詳細は `TestingGuide.md`）にあります。外部言語パックの配置方法は [QBTemplate/Languages/README.md](QBTemplate/Languages/README.md) にあります。

## テスト構成と責務分離

`QBTemplate.sln` にはアプリ本体と `tests/QBTemplate.Tests/QBTemplate.Tests.csproj` の2プロジェクトがあります。テストプロジェクトはアプリ本体を `ProjectReference` で参照し、`libQBAvalonia` はアプリ本体のNuGet参照を経由して利用します。テンプレート固有の機能と共通ライブラリとの結合はQBTemplate側、共通ライブラリ単体の動作はlibQBAvalonia側の `libQBAvalonia.Tests` が検証します。

`QBTemplate.Tests` の構成と引継ぎ方は次のとおりです。

| 区分 | 配置 | 新アプリ複写時の扱い |
|---|---|---|
| ① テンプレート／デモ保守専用 | `Demo/`（`SamplePageTests.cs`、`CollectionsRevisitTests.cs`、`SettingFormatCompatibilityTests.cs`） | **除外**（新アプリへ複写しない） |
| ② 新アプリ共通基盤テスト | ルートの `AssemblyInfo.cs`・`HeadlessTestSession.cs` および `Core/` 配下 | **引継ぎ**（名前空間・参照・既定ページを新アプリに合わせて更新） |
| ③ 共通 Support＋製品固有雛形 | `Support/`（`BindingLogCaptureSink.cs`、`FakeDialogService.cs`、`IsolatedTestDirectory.cs`）および `Templates/`（`AppInitializationSmokeTests.cs`、`PageHeadlessTestTemplate.cs`、`IoBoundaryTestTemplate.cs`） | **引継ぎ**（`AppInitializationSmokeTests` で `license.txt` のアプリ用ライセンス未追加を検出。製品機能追加時は雛形に沿って実アサーションを実装し、空 PASS テストを作らない） |

## 発行手順（3 OS CLI 正本）

GUI 実機検証や配布物の生成は `dotnet publish` CLI を正本とします（対象 RID：`win-x64`（主対象）、`linux-x64`・`osx-arm64`（実験的・参考））。GUI スモークではディレクトリ形式（`PublishSingleFile=false`）を推奨します。

```sh
dotnet publish QBTemplate/QBTemplate.csproj -c Release -r win-x64 --self-contained true
dotnet publish QBTemplate/QBTemplate.csproj -c Release -r linux-x64 --self-contained true
dotnet publish QBTemplate/QBTemplate.csproj -c Release -r osx-arm64 --self-contained true
```

- **クロス発行と実機確認の区別**：Windows ホストからの `linux-x64`／`osx-arm64` 発行成功はバイナリ生成実績であり、対象 OS での実起動・GUI 動作の保証ではありません。実機 GUI 確認は [docs/RealMachineTestTemplate.md](docs/RealMachineTestTemplate.md) に従って記録してください。
- **Linux 側の実行前提**：Windows で zip 等に圧縮すると実行権限が落ちるため、展開後に `chmod +x ./QBTemplate` が必要です。
- **macOS の制約と仕組みの区別**：Avalonia 12.2.0／.NET 10 の構成での観察（12.2.1 での再確認は未実施）では `<IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>` が CoreCLR 起動失敗を起こすため使用しません。また、コード署名（`codesign`）、Gatekeeper、Quarantine 属性解除（`xattr -dr com.apple.quarantine`）、Apple 公証（`notarytool`）はそれぞれ別個の仕組みであり、一方を他方の恒久代替として扱いません。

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
- 新アプリ本体の libQBAvalonia 2.0.0 への PackageReference を引き継ぎ、NuGet で復元する。テストプロジェクトは新アプリ本体を ProjectReference で参照する。
- .git・.vs・bin・obj・README専用の docs/images/QBTemplate.webp・テストの Demo/（テンプレート／デモ保守専用テスト）はコピーしない。
- 共通基盤テスト（Core/・Support/・Templates/・AssemblyInfo.cs・HeadlessTestSession.cs）は新Projectのテストプロジェクトへ引き継ぎ、名前空間・参照・既定ページを合わせる。xUnit v3 / Microsoft.Testing.Platform を使う場合は global.json も複写する。
- `Resources/license.txt` の先頭に新アプリのライセンスを追加し、QBTemplateのMIT区間と引き継ぐ依存ライブラリの通知を保持する。手順は [ライセンスガイド](docs/LicenseGuide.md) を参照。
- 7つのデモページはデモ用。新アプリの画面が明確な場合は、不要なView・ViewModel・DI/ナビゲーション登録・関連リソースを削除する。画面が未確定なら一時的な保持を明示し、完成した機能として扱わない。
- 新アプリ固有の機能は、指定された要件の範囲で実装する。未指定の機能や仕様は推測して追加しない。
- 新ProjectのREADMEを、そのアプリの目的と実際の構成に合わせて作成する。テンプレートのREADMEをそのまま残さない。
- restore/build/testを実行し、可能な範囲で起動・画面切り替え・設定・言語切り替え等を確認する。
- コピー対象・除外対象・名称変更・サンプル削除・依存関係・検証結果を最後に報告する。
- Gitの初期化はREADMEのルールに従う。コミット・pushは明示的な依頼なしに行わない。

作業は複写 → 名称変更 → 不要なサンプル整理 → 検証の順に進めてください。
```

> **補足:** 画面の仕様がまだない段階では、デモ画面の削除を急いでナビゲーション機構まで壊さないようにしてください。一方、画面が確定した後は「テストが参照している」という理由で不要なデモ画面を残さないことが重要です。

## 使用条件

ユーザーがQBTemplateを雛形として使用するよう明示した場合、指定されたProjectPathへ複写して使用します。名称やProjectカテゴリの類似だけを理由に、QBTemplateの使用や複写先を推測しません。

## 複写

- QBTemplate自体は変更しません。
- 指定されたProjectPathの末尾を新Project名として使用します。
- アプリ本体ソース資産と `.gitignore`、`.gitattributes`、`tools/settings/`、`tools/localization/` を複写します。アプリ本体の `libQBAvalonia` 2.0.0 への `PackageReference` を引き継ぎます。
- `docs/images/QBTemplate.webp` はテンプレートのREADME専用画像です。製品のビルド・配布や新アプリの複写には含めません。
- `global.json` は、新Projectで xUnit v3（`Microsoft.Testing.Platform`）テストランナーを引き継ぐ場合、または SDK 選択を固定する必要がある場合に複写します（テストプロジェクトを持たない最小構成では不要です）。
- `.git`、`.vs`、`.claude`、`graphify-out`、`bin`、`obj`、`TestResults` およびその他の環境固有情報・生成物は複写しません。
- `tests/` は **区分別に選別複写** します。`Demo/`（テンプレート／デモ保守専用テスト）は複写しません。共通基盤テスト（`AssemblyInfo.cs`、`HeadlessTestSession.cs`、`Core/`、`Support/`、`Templates/`）を引き継ぎ、テストプロジェクト名・名前空間・`ProjectReference`・既定ページを新Projectに合わせて調整します。
- `Resources/license.txt` の先頭に新Projectのライセンスを追加します。手順は [ライセンスガイド](docs/LicenseGuide.md) を参照してください。
- コピー、名称変更、内容置換、検証を段階的に行い、前段階の結果を確認してから次へ進みます。
- 本READMEは雛形の使用手順です。複写先へそのまま残さず、新Projectの目的と現在の構成を記述したProject READMEを作成します。

## 名称変更

- フォルダ名、ソリューション名、Project名、ルート名前空間、リソースファイル名、コード・設定・文書内のProject識別子を `QBTemplate` から新Project名へ変更します。
- `InternalsVisibleTo` やテストプロジェクトの参照先・名前空間も新Project名に合わせて更新します。
- ファイル名・フォルダ名の変更と、ファイル内容の置換を区別して確認します。
- `Models/SettingDefinitions.toml` の `namespace` を新Project名に変更して `python tools/settings/generate_settings.py` を実行し、`--check` が成功することを確認します。
- 変更後、複写先のソース資産に意図しない `QBTemplate` の名称や識別子が残っていないことを確認します。
- 雛形であることを説明するProject README等の記述では、由来を示す名称として `QBTemplate` を使用できます。

## Git

- QBTemplateのGit履歴は引き継ぎません。
- 複写と名称変更の完了後、複写先で独立したGitリポジトリを初期化します。
- 初期コミットは、ユーザーから明示的に依頼された場合のみ行います。

## 初期範囲

- QBTemplateが持つAvalonia（Fluentテーマ）、CommunityToolkit.Mvvm、DI、Navigation（2つの表示領域によるページ切替）、言語・リソース等の既存構成を、新Projectの初期基盤として引き継ぎます。
- 新Project固有の機能や、未確定の画面・保存形式・外部連携等は、立ち上げ作業へ推測で実装しません。
- 7つのデモページの雛形画面・ViewModel・関連する登録やリソースは、動作説明用のサンプルです。新Project固有の画面に置き換える際は不要なサンプルを削除し、ShellViewModelのメニュー、Models/Pages.cs、ApplicationHostServiceの起動ページ対応表を更新し、`Models/SettingDefinitions.toml` の起動ページの初期値を残すページに揃えて生成し直します。関連リソースとマニュアルも更新します。
- 初期段階で必要な画面が未確定の場合に限り、サンプル画面を一時的に残せます。ただし、QBTemplateのテストやサンプルへの依存を理由に、不要な画面を恒久的に残しません。

## 検証

- テンプレート元ディレクトリへ依存しない状態で、新Projectのソリューションを `restore`・`build`（Debug／Release 警告 0）・`test` し、全件 PASS を確認します。
- 引き継いだ `AppInitializationSmokeTests` により、`Resources/license.txt` の先頭に新アプリのライセンスがあり、プレースホルダーが残っていないことを確認します。
- アプリを起動し、各ページの表示、ダイアログ、言語・テーマ切替が動作することを確認します（実機検証記録は [docs/RealMachineTestTemplate.md](docs/RealMachineTestTemplate.md) を参照）。
- 複写先で `libQBAvalonia` 2.0.0 がNuGetから復元され、テストプロジェクトの `ProjectReference` が新アプリ本体を参照することを確認します。
- 意図しない `QBTemplate` の残存、`Demo/` テストや `.git`・`bin`・`obj` 等の除外対象フォルダの混入、古いGit履歴の混入がないことを確認します。
- 不要となった7つのデモページのサンプル画面・ViewModel・登録・参照が、新Projectに残っていないことを確認します。
- Project README、WorkのStatus、必要なhistoryを現行runtime Standardに従って作成・更新します。

## ライセンス

QBTemplateは [MIT License](LICENSE) で提供します。アプリ内の `QBTemplate/Resources/license.txt` は、先頭にQBTemplateのMITライセンス原文を置き、後続に依存ライブラリのライセンスと通知を記載します。引き継ぐ通知と変更する箇所は [ライセンスガイド](docs/LicenseGuide.md) を参照してください。
