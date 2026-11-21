using System.Globalization;
using libQBAvalonia.Enums;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using QBTemplate.Class.Enums;
using QBTemplate.Class.Services;
using Xunit;

namespace libQBAvalonia.Tests;

// 設定サービス(M-3)の、言語コードのフォールバック、起動中止時の原本保護、保存失敗の伝播を検証する。
// 言語の適用は静的なカルチャを書き換えるため、各テストの後で既定へ戻す
public sealed class SettingServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "QBSettingTests", Guid.NewGuid().ToString("N"));

    private readonly CultureInfo _originalCulture = Thread.CurrentThread.CurrentCulture;

    private readonly CultureInfo _originalUiCulture = Thread.CurrentThread.CurrentUICulture;

    // 読み込みの失敗を再現し、Saveが呼ばれたかを記録するストア
    private sealed class ThrowingStore(SettingStoreException exception) : ISettingStore<AppSettings>
    {
        public int SaveCount { get; private set; }

        public SettingLoadResult<AppSettings> Load() => throw exception;

        public void Save(AppSettings settings) => SaveCount++;
    }

    public SettingServiceTests()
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

    [Fact]
    public void Load_InvalidLanguageOnly_FallsBackToEnUsAndKeepsOtherSettings()
    {
        File.WriteAllText(
            SettingPath,
            "BaseTheme = \"Light\"\nThemeColor = \"Red\"\nLanguage = \"not a language!\"\nStartUpPage = \"Page3\"\n");
        var service = CreateService();

        var report = service.Load();

        Assert.True(report.IsLanguageInvalid);
        Assert.Equal("not a language!", report.InvalidLanguage);
        Assert.False(report.IsFileInvalid);

        Assert.Equal("en-US", service.Language);
        Assert.Equal(BaseTheme.Light, service.BaseTheme);
        Assert.Equal("Red", service.ThemeColor);
        Assert.Equal(Pages.Page3, service.StartUpPage);

        // ファイル自体は不正ではないので、バックアップは作られない
        Assert.Empty(Directory.GetFiles(_directory, "*.bak"));
    }

    [Fact]
    public void Load_ValidSettings_HasNoWarning()
    {
        File.WriteAllText(SettingPath, "Language = \"ja-JP\"\nThemeColor = \"Teal\"\n");
        var service = CreateService();

        var report = service.Load();

        Assert.False(report.IsFileInvalid);
        Assert.False(report.IsLanguageInvalid);
        Assert.Equal("ja-JP", service.Language);
        Assert.Equal("Teal", service.ThemeColor);
    }

    [Fact]
    public void Load_FileMissing_StartsWithDefaultsAndNoWarning()
    {
        var service = CreateService();

        var report = service.Load();

        Assert.False(report.IsFileInvalid);
        Assert.False(report.IsLanguageInvalid);
        Assert.Equal("en-US", service.Language);
        Assert.Equal(Pages.Page1, service.StartUpPage);
    }

    [Fact]
    public void Load_InvalidFile_UsesDefaultsAndReportsTheBackup()
    {
        File.WriteAllText(SettingPath, "StartUpPage = \"Page99\"\nThemeColor = \"Red\"\n");
        var service = CreateService();

        var report = service.Load();

        Assert.True(report.IsFileInvalid);
        Assert.True(File.Exists(report.BackupPath));
        Assert.Equal("StartUpPage = \"Page99\"\nThemeColor = \"Red\"\n", File.ReadAllText(report.BackupPath));

        // ファイル全体が不正なので、正常な項目も含めて既定値になる
        Assert.Equal("Steel", service.ThemeColor);
        Assert.Equal(Pages.Page1, service.StartUpPage);
    }

    [Fact]
    public void Load_ReadFailure_Throws_AndSaveNeverOverwritesTheOriginal()
    {
        var store = new ThrowingStore(new SettingReadException(SettingPath, new IOException("locked")));
        var service = new SettingService(store, null!);

        Assert.Throws<SettingReadException>(() => service.Load());

        // 起動を中止した後の終了処理でSaveが呼ばれても、既定値で原本を上書きしない
        service.Save();
        Assert.Equal(0, store.SaveCount);
    }

    [Fact]
    public void Load_ReadFailureOnRealFile_LeavesTheFileUntouched()
    {
        var original = "ThemeColor = \"Red\"\n";
        File.WriteAllText(SettingPath, original);
        var service = CreateService();

        using (new FileStream(SettingPath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Throws<SettingReadException>(() => service.Load());
            service.Save();
        }

        Assert.Equal(original, File.ReadAllText(SettingPath));
        Assert.Equal([SettingPath], Directory.GetFileSystemEntries(_directory));
    }

    [Fact]
    public void Save_Failure_IsNotTreatedAsSuccess()
    {
        File.WriteAllText(SettingPath, "ThemeColor = \"Red\"\n");
        var service = CreateService();
        service.Load();
        service.ThemeColor = "Blue";

        using (new FileStream(SettingPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.Throws<SettingSaveException>(() => service.Save());
        }

        Assert.Equal("ThemeColor = \"Red\"\n", File.ReadAllText(SettingPath));
    }

    [Fact]
    public void SaveAfterLoad_PersistsAndReloads()
    {
        var service = CreateService();
        service.Load();
        service.ThemeColor = "Orange";
        service.Language = "ja-JP";
        service.StartUpPage = Pages.Page5;
        service.Save();

        var reloaded = CreateService();
        var report = reloaded.Load();

        Assert.False(report.IsFileInvalid);
        Assert.False(report.IsLanguageInvalid);
        Assert.Equal("Orange", reloaded.ThemeColor);
        Assert.Equal("ja-JP", reloaded.Language);
        Assert.Equal(Pages.Page5, reloaded.StartUpPage);
    }

    [Fact]
    public void InitialLanguage_DoesNotDependOnTheOsUiCulture_BeforeSettingsAreLoaded()
    {
        LocalizationManager.Instance.RegisterResourceManager("QBTemplate.Resources", QBTemplate.Resources.ResourceManager);

        // OSのUI言語が日本語の環境を再現し、Appが起動時に行う初期言語の適用を行う
        Thread.CurrentThread.CurrentUICulture = new CultureInfo("ja-JP");
        LocalizationManager.Instance.SetCulture("ja-JP");
        SettingService.ApplyLanguage(SettingService.DefaultLanguage);

        // 読み込み失敗による起動中止の通知(設定の読み込み前に表示される)が英語になる
        var message = QBTemplate.Class.StartupNotice.StartupFailure(
            new SettingReadException(SettingPath, new IOException("locked")), SettingPath);
        Assert.Contains("could not be read", message);
        Assert.Equal("en-US", Thread.CurrentThread.CurrentUICulture.Name);
        Assert.Equal("en-US", QBTemplate.Resources.Culture.Name);
    }

    [Fact]
    public void Load_SavedJapanese_SwitchesStartupNoticesToJapanese_ThenCanSwitchBack()
    {
        LocalizationManager.Instance.RegisterResourceManager("QBTemplate.Resources", QBTemplate.Resources.ResourceManager);
        SettingService.ApplyLanguage(SettingService.DefaultLanguage);
        File.WriteAllText(SettingPath, "Language = \"ja-JP\"\n");
        var service = CreateService();

        service.Load();

        var ja = QBTemplate.Class.StartupNotice.SaveFailure(new SettingSaveException(SettingPath, new IOException("x")));
        Assert.Contains("保存できませんでした", ja);

        // 起動後の動的な言語切り替えが従来どおり動く
        service.Language = "en-US";
        var en = QBTemplate.Class.StartupNotice.SaveFailure(new SettingSaveException(SettingPath, new IOException("x")));
        Assert.Contains("could not be saved", en);
    }

    [Fact]
    public void Load_FileMissing_StaysEnglishEvenWhenTheOsIsJapanese()
    {
        LocalizationManager.Instance.RegisterResourceManager("QBTemplate.Resources", QBTemplate.Resources.ResourceManager);
        Thread.CurrentThread.CurrentUICulture = new CultureInfo("ja-JP");
        SettingService.ApplyLanguage(SettingService.DefaultLanguage);
        var service = CreateService();

        service.Load();

        Assert.Equal("en-US", service.Language);
        Assert.Contains("could not be saved",
            QBTemplate.Class.StartupNotice.SaveFailure(new SettingSaveException(SettingPath, new IOException("x"))));
    }

    [Theory]
    [InlineData("en-US", true)]
    [InlineData("ja-JP", true)]
    [InlineData("fr-FR", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData(null, false)]
    [InlineData("not a language!", false)]
    [InlineData("en_US_!!", false)]
    public void IsValidLanguageCode_ChecksTheCodeItself(string? code, bool expected)
    {
        Assert.Equal(expected, SettingService.IsValidLanguageCode(code!));
    }
}
