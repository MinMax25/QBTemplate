# QBTemplate

**English** | [日本語](README.ja.md)

[![.NET](https://img.shields.io/badge/.NET-10.0-blueviolet)](https://dotnet.microsoft.com/)
[![Avalonia UI](https://img.shields.io/badge/Avalonia%20UI-12.2.1-purple)](https://avaloniaui.net/)
[![CommunityToolkit.Mvvm 8.4.2](https://img.shields.io/badge/CommunityToolkit.Mvvm-8.4.2-orange)](https://www.nuget.org/packages/CommunityToolkit.Mvvm/8.4.2)
[![libQBAvalonia 2.0.0](https://img.shields.io/badge/libQBAvalonia-2.0.0-slateblue)](https://www.nuget.org/packages/libQBAvalonia/2.0.0)

A template for creating new C# and Avalonia application projects. It uses Avalonia (Fluent theme), CommunityToolkit.Mvvm and DI, with shared navigation, settings and localization features. It uses the libQBAvalonia 2.0.0 NuGet package.

<img width="1302" height="832" alt="QBTemplate Text Input page" src="docs/images/QBTemplate.webp" />

## Supported operating systems and verification status

- **Windows (`win-x64`) is the primary target**. Linux (`linux-x64`) and macOS (`osx-arm64`) are experimental/reference support, without guarantees for all environments.
- Linux GUI verification is limited to Ubuntu 24.04.5 LTS (x86_64, VMware VM, GNOME/Wayland, `ja_JP.UTF-8`) at **100% display scaling**: startup, language and appearance switching, common dialogs, Japanese display and input, manual display, settings persistence, single-instance operation, normal shutdown, and notifications for invalid settings files, read denial and save failures. Duplicate launch via SSH and 150% scaling remain unverified. Other distributions, versions, display environments and font configurations, including environments without candidate fonts or selecting the second or later candidate, remain unverified.
- **100% display scaling is assumed**. Other scaling may cause clipping or operational limitations. This is a QBTemplate design and usage condition, not a general libQBAvalonia limitation. On Linux at 200%, the settings page at the bottom of navigation may be unreachable even after adjusting window height (cause undetermined).
- Even at 100%, the Japanese “Option details” label on the Selection page is partially clipped due to fixed width on Linux (cause undetermined; QBTemplate fixed-width layout may be responsible and remains an improvement item). This is separate from the 200% limitation.
- macOS has not been tested on an actual machine. Successful three-OS CI does not establish GUI operation.
- Linux selects a default font at startup ([LinuxDefaultFont.cs](QBTemplate/Utilities/LinuxDefaultFont.cs)). If fontconfig matches a non-OpenType/TrueType font such as Type 1, Avalonia 12.2.x may fail to resolve the default font and start. It selects the first existing family (matching family name) satisfying necessary SFNT conditions (tables and cmap) from Noto Sans, DejaVu Sans and Liberation Sans, assigning it to `FontManagerOptions.DefaultFamilyName`. These checks do not guarantee startup; candidates can be changed by the application. If none qualifies, no override is specified, Avalonia defaults apply, and diagnostics are written to Trace. Startup is not guaranteed in that case. Users are not required to modify their system fonts.

## Development setup

The target is .NET 10 (`net10.0`). A compatible SDK and NuGet sources are required. CI uses SDK 10.0.404.

Clone QBTemplate and run from its root. The shared library libQBAvalonia 2.0.0 is restored from NuGet.org.

```powershell
git clone https://github.com/MinMax25/QBTemplate.git
cd QBTemplate
dotnet restore QBTemplate.sln
dotnet build QBTemplate.sln -c Debug --no-restore
dotnet build QBTemplate.sln -c Release --no-restore
dotnet test --solution QBTemplate.sln -c Debug --no-build
dotnet test --solution QBTemplate.sln -c Release --no-build
```

If cloning requires access, obtain repository permissions and GitHub authentication. Do not commit local Setting.toml or credentials.

Tests use xUnit.net v3. Root global.json selects Microsoft.Testing.Platform as the dotnet test runner, so run these commands from the repository root. In Visual Studio, open QBTemplate.sln and use Test Explorer.

Python 3.11 or later is required only when changing settings definitions, not for building, testing or running. Define settings in QBTemplate/Models/SettingDefinitions.toml and run the following from the repository root to generate *.g.cs. See [docs/Settings.md](docs/Settings.md).

```sh
python tools/settings/generate_settings.py
python tools/settings/generate_settings.py --check
```

## Features

- MVVM desktop application template using Avalonia (Fluent theme) and CommunityToolkit.Mvvm.
- Sidebar navigation and per-page display state retention.
- Two built-in languages (en-US and ja-JP) and external language packs without rebuilding; switching without restart. Only the two built-in languages are officially supported. The seven bundled languages are samples without guarantees of translation quality or completeness (missing entries fall back to English). Validate translations with `python tools/localization/localization.py check`.
- TOML settings persistence and protection against abnormal settings files (backup, decision to continue or stop startup, and notification).

## UI samples

| Page | Operations |
|---|---|
| Text Input | Required input validation (TextBox with clear button), multiline text, ranged numeric input |
| Selection | ComboBox with clear button, FlyoutColorPicker, CheckBox, RadioButton and Slider binding |
| Buttons | ToggleButton and RelayCommand with execution conditions |
| Collections | ListBox and DataGrid selection, editing, sorting, filtering with clear button, grouping and count status bar |
| Layout | GridSplitter, Expander, TabControl, ScrollViewer |
| Dialogs | Message, custom, three-button, file and folder dialogs |
| Progress | Inline, overlay and modal progress and cancellation |
| Settings | Startup page, theme, accent color, language |

## Documentation

| Document | Contents |
|---|---|
| [docs/Overview.md](docs/Overview.md) | Overall features, environment, four-layer test model and shared library responsibilities |
| [docs/Architecture.md](docs/Architecture.md) | Architecture, responsibilities, DI, startup/shutdown, single-instance design and library relationship |
| [docs/Icons.md](docs/Icons.md) | Designing, registering and verifying app icons |
| [docs/LicenseGuide.md](docs/LicenseGuide.md) | Template license, About display and distribution notices |
| [docs/Navigation.md](docs/Navigation.md) | Navigation, DI attributes, PageCacheMode, two-region visual tree caching and page lifetime |
| [docs/Localization.md](docs/Localization.md) | Built-in languages, external packs, dynamic switching and startup language |
| [docs/Settings.md](docs/Settings.md) | Settings location, TOML, load errors, backup and save |
| [docs/RealMachineTestTemplate.md](docs/RealMachineTestTemplate.md) | Three-OS actual GUI smoke and layer-four external integration test record template |

For shared library setup see [development setup](#development-setup). Specifications and testing guidance are in the [libQBAvalonia repository](https://github.com/MinMax25/libQBAvalonia) under docs/ (TestingGuide.md for testing). External language pack placement is described in [QBTemplate/Languages/README.md](QBTemplate/Languages/README.md).

## Test structure and responsibilities

QBTemplate.sln contains the application and tests/QBTemplate.Tests/QBTemplate.Tests.csproj. Tests reference the application via ProjectReference and consume libQBAvalonia through the application's NuGet reference. QBTemplate tests template-specific features and integration; libQBAvalonia.Tests verifies the shared library itself.

| Category | Location | Treatment when copying |
|---|---|---|
| 1. Template/demo maintenance only | Demo/ (SamplePageTests.cs, CollectionsRevisitTests.cs, SettingFormatCompatibilityTests.cs) | **Exclude** |
| 2. Common application infrastructure tests | Root AssemblyInfo.cs and HeadlessTestSession.cs, and Core/ | **Retain**; adapt namespaces, references and default page |
| 3. Common support and product-specific templates | Support/ (BindingLogCaptureSink.cs, FakeDialogService.cs, IsolatedTestDirectory.cs) and Templates/ (AppInitializationSmokeTests.cs, PageHeadlessTestTemplate.cs, IoBoundaryTestTemplate.cs) | **Retain**; AppInitializationSmokeTests detects missing app license in license.txt. Implement real assertions for product features, not empty passing tests |

## Publishing (three-OS CLI source of truth)

Use dotnet publish CLI as the authoritative method for actual GUI verification and distribution artifacts. RIDs: win-x64 (primary), linux-x64 and osx-arm64 (experimental/reference). Directory output (PublishSingleFile=false) is recommended for GUI smoke tests.

```sh
dotnet publish QBTemplate/QBTemplate.csproj -c Release -r win-x64 --self-contained true
dotnet publish QBTemplate/QBTemplate.csproj -c Release -r linux-x64 --self-contained true
dotnet publish QBTemplate/QBTemplate.csproj -c Release -r osx-arm64 --self-contained true
```

- **Cross-publishing versus actual verification:** successful Linux/macOS publishing from Windows establishes binary generation, not startup or GUI operation on the target OS. Record actual GUI verification using [docs/RealMachineTestTemplate.md](docs/RealMachineTestTemplate.md).
- **Linux execution:** Windows zip archives may lose executable permissions; run `chmod +x ./QBTemplate` after extraction.
- **macOS limitations and mechanisms:** observations with Avalonia 12.2.0/.NET 10 (not rechecked on 12.2.1) showed that `<IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>` causes CoreCLR startup failure, so do not use it. Code signing (codesign), Gatekeeper, quarantine removal (xattr -dr com.apple.quarantine) and Apple notarization (notarytool) are separate mechanisms; do not treat one as a permanent substitute for another.

## Example request for AI development agents

The following prompt is an example for Codex, Claude Code or Antigravity. **Replace the template location, absolute new project path and application purpose with actual values.** Do not infer destination or features from the example alone.

```text
Create a new application project using QBTemplate (C# / Avalonia).

Template: C:\workspace\QBTemplate
New project destination (ProjectPath): C:\workspace\MyNewApp
Application purpose: (enter the purpose here)

Before working, review QBTemplate README.md and docs/ and follow the copying, renaming, initial scope and verification rules.

Requirements:
- Do not modify QBTemplate; create an independent project at ProjectPath.
- Use the final component of ProjectPath as the project name; rename the solution, project, namespaces and related identifiers.
- Retain the libQBAvalonia 2.0.0 PackageReference and restore via NuGet. Tests reference the new application via ProjectReference.
- Do not copy .git, .vs, bin, obj, README-only docs/images/QBTemplate.webp or Demo/ maintenance tests.
- Retain Core/, Support/, Templates/, AssemblyInfo.cs and HeadlessTestSession.cs in the new test project; adapt namespaces, references and default page. Copy global.json when using xUnit v3 / Microsoft.Testing.Platform.
- Add the new application's license at the beginning of Resources/license.txt; preserve QBTemplate MIT text and inherited dependency notices. See docs/LicenseGuide.md.
- The seven demo pages are samples. When the new screens are defined, remove unnecessary views, ViewModels, DI/navigation registrations and related resources. If undefined, explicitly retain samples temporarily, not as completed features.
- Implement only specified application requirements; do not invent features or specifications.
- Create a README reflecting the new application's purpose and actual structure; do not retain the template README unchanged.
- Run restore/build/test and verify startup, navigation, settings and language switching where possible.
- Report copied/excluded items, renaming, sample removal, dependencies and verification results.
- Initialize Git according to README rules. Do not commit or push without explicit instruction.

Proceed in order: copy, rename, remove unnecessary samples, verify.
```

> **Note:** If screen specifications are not yet available, do not rush to delete demos and break navigation. Once screens are defined, do not retain unnecessary demos merely because tests reference them.

## Usage conditions

Use QBTemplate only when explicitly requested, copying it to the specified ProjectPath. Do not infer template use or destination from similar names or project categories.

## Copying

- Do not modify QBTemplate itself.
- Use the final component of ProjectPath as the new project name.
- Copy application source assets, .gitignore, .gitattributes, tools/settings/ and tools/localization/. Retain the libQBAvalonia 2.0.0 PackageReference.
- docs/images/QBTemplate.webp is README-only; exclude it from product build, distribution and new project copying.
- Copy global.json when retaining the xUnit v3 (Microsoft.Testing.Platform) runner or pinning SDK selection; unnecessary for a minimal configuration without tests.
- Exclude .git, .vs, .claude, graphify-out, bin, obj, TestResults and other environment-specific information and generated artifacts.
- **Selectively copy tests/**: exclude Demo/ maintenance tests; retain AssemblyInfo.cs, HeadlessTestSession.cs, Core/, Support/ and Templates/. Adapt test project name, namespaces, ProjectReference and default page.
- Add the new project license at the beginning of Resources/license.txt. See [license guide](docs/LicenseGuide.md).
- Perform copying, renaming, content replacement and verification in stages, checking each before proceeding.
- This README is the template usage guide. Create a new project README describing its purpose and current structure instead of retaining this one unchanged.

## Renaming

- Rename folders, solution, project, root namespace, resource filenames and project identifiers in code, settings and documents from QBTemplate to the new name.
- Update InternalsVisibleTo and test project references and namespaces.
- Check file/folder renaming separately from content replacement.
- Update namespace in Models/SettingDefinitions.toml, run `python tools/settings/generate_settings.py` and verify --check succeeds.
- Check that no unintended QBTemplate names or identifiers remain in copied source assets.
- The name QBTemplate may remain in documentation describing the template origin.

## Git

- Do not inherit QBTemplate Git history.
- Initialize an independent Git repository at the destination after copying and renaming.
- Make the initial commit only when explicitly requested by the user.

## Initial scope

- Retain Avalonia (Fluent theme), CommunityToolkit.Mvvm, DI, navigation (two display regions), language and resource infrastructure as the initial foundation.
- Do not invent project-specific functionality, undefined screens, storage formats or external integration during setup.
- The seven demo views, ViewModels, registrations and resources are samples. When replacing them with project-specific screens, remove unnecessary samples and update the ShellViewModel menu, Models/Pages.cs and ApplicationHostService startup-page mapping. Align the initial startup page in Models/SettingDefinitions.toml with retained pages and regenerate. Update related resources and manuals.
- Retain samples temporarily only when required screens are undefined. Do not permanently retain unnecessary screens because of template tests or sample dependencies.

## Verification

- Restore, build (Debug/Release, zero warnings) and test the new solution independently of the template directory; verify all tests pass.
- Use inherited AppInitializationSmokeTests to verify the new application license appears first in Resources/license.txt and no placeholder remains.
- Launch the app and verify pages, dialogs, language and theme switching; record actual machine verification using [docs/RealMachineTestTemplate.md](docs/RealMachineTestTemplate.md).
- Verify libQBAvalonia 2.0.0 is restored from NuGet and test ProjectReference points to the new application.
- Check for unintended QBTemplate remnants, excluded Demo/ tests, .git/bin/obj directories and old Git history.
- Verify unnecessary demo views, ViewModels, registrations and references do not remain.
- Create/update project README, Work Status and required history according to the current runtime Standard.

## License

QBTemplate is provided under the [MIT License](LICENSE). QBTemplate/Resources/license.txt starts with the original QBTemplate MIT license, followed by dependency licenses and notices. See the [license guide](docs/LicenseGuide.md) for inherited notices and required changes.
