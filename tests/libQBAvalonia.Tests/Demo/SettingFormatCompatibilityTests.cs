using System.Globalization;
using libQBAvalonia.Enums;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using Xunit;
using QBTemplate.Models;
using QBTemplate.Services;

namespace libQBAvalonia.Tests;

// テンプレートの現在の設定項目について、保存内容がキー・値・順序まで変わらないことを確認する。
// 項目を追加・変更する派生アプリでは内容が変わるため、引き継がない(Demo区分)
public sealed class SettingFormatCompatibilityTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "QBSettingFormatTests", Guid.NewGuid().ToString("N"));

    private readonly CultureInfo _originalCulture = Thread.CurrentThread.CurrentCulture;

    private readonly CultureInfo _originalUiCulture = Thread.CurrentThread.CurrentUICulture;

    public SettingFormatCompatibilityTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        LocalizationManager.Instance.SetCulture("en-US");
        QBTemplate.Resources.Culture = new CultureInfo("en-US");
        Thread.CurrentThread.CurrentCulture = _originalCulture;
        Thread.CurrentThread.CurrentUICulture = _originalUiCulture;

        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private string SettingPath => Path.Combine(_directory, "Setting.toml");

    private SettingService CreateService() => new(new TomlSettingStore<AppSettings>(SettingPath), null!);

    // 設定コード生成を導入する前の版が保存した内容。キー、値、順序の互換を確認する固定データ
    private const string SavedDefaults =
        "BaseTheme = \"Dark\"\nThemeColor = \"Steel\"\nLanguage = \"en-US\"\nStartUpPage = \"TextInput\"\n";

    private const string SavedChanges =
        "BaseTheme = \"Light\"\nThemeColor = \"Orange \\\"quoted\\\"\"\nLanguage = \"ja-JP\"\nStartUpPage = \"Layout\"\n";

    [Fact]
    public void Save_WithoutAFile_WritesTheSameDefaultsAsBefore()
    {
        var service = CreateService();
        service.Load();

        service.Save();

        Assert.Equal(SavedDefaults, File.ReadAllText(SettingPath));
    }

    [Fact]
    public void LoadAndSave_OfAnExistingFile_KeepsKeysValuesAndOrder()
    {
        File.WriteAllText(SettingPath, SavedChanges);
        var service = CreateService();
        service.Load();

        Assert.Equal(BaseTheme.Light, service.BaseTheme);
        Assert.Equal("Orange \"quoted\"", service.ThemeColor);
        Assert.Equal("ja-JP", service.Language);
        Assert.Equal(Pages.Layout, service.StartUpPage);

        service.Save();

        Assert.Equal(SavedChanges, File.ReadAllText(SettingPath));
    }
}
