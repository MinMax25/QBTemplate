using System.Globalization;
using libQBAvalonia.Enums;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using Xunit;
using QBTemplate.Models;
using QBTemplate.Services;

namespace libQBAvalonia.Tests;

public sealed class SettingServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "QBSettingTests", Guid.NewGuid().ToString("N"));

    private readonly CultureInfo _originalCulture = Thread.CurrentThread.CurrentCulture;

    private readonly CultureInfo _originalUiCulture = Thread.CurrentThread.CurrentUICulture;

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
            "BaseTheme = \"Light\"\nThemeColor = \"Red\"\nLanguage = \"not a language!\"\nStartUpPage = \"Dialogs\"\n");
        var service = CreateService();

        var report = service.Load();

        Assert.True(report.IsLanguageInvalid);
        Assert.Equal("not a language!", report.InvalidLanguage);
        Assert.False(report.IsFileInvalid);

        Assert.Equal("en-US", service.Language);
        Assert.Equal(BaseTheme.Light, service.BaseTheme);
        Assert.Equal("Red", service.ThemeColor);
        Assert.Equal(Pages.Dialogs, service.StartUpPage);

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
        Assert.Equal(Pages.TextInput, service.StartUpPage);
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

        Assert.Equal("Steel", service.ThemeColor);
        Assert.Equal(Pages.TextInput, service.StartUpPage);
    }

    [Fact]
    public void Load_ReadFailure_Throws_AndSaveNeverOverwritesTheOriginal()
    {
        var store = new ThrowingStore(new SettingReadException(SettingPath, new IOException("locked")));
        var service = new SettingService(store, null!);

        Assert.Throws<SettingReadException>(() => service.Load());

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
        service.StartUpPage = Pages.Layout;
        service.Save();

        var reloaded = CreateService();
        var report = reloaded.Load();

        Assert.False(report.IsFileInvalid);
        Assert.False(report.IsLanguageInvalid);
        Assert.Equal("Orange", reloaded.ThemeColor);
        Assert.Equal("ja-JP", reloaded.Language);
        Assert.Equal(Pages.Layout, reloaded.StartUpPage);
    }

    [Fact]
    public void InitialLanguage_DoesNotDependOnTheOsUiCulture_BeforeSettingsAreLoaded()
    {
        LocalizationManager.Instance.RegisterResourceManager("QBTemplate.Resources", QBTemplate.Resources.ResourceManager);

        Thread.CurrentThread.CurrentUICulture = new CultureInfo("ja-JP");
        LocalizationManager.Instance.SetCulture("ja-JP");
        SettingService.ApplyLanguage(SettingService.DefaultLanguage);

        var message = QBTemplate.Services.StartupNotice.StartupFailure(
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

        var ja = QBTemplate.Services.StartupNotice.SaveFailure(new SettingSaveException(SettingPath, new IOException("x")));
        Assert.Contains("保存できませんでした", ja);

        service.Language = "en-US";
        var en = QBTemplate.Services.StartupNotice.SaveFailure(new SettingSaveException(SettingPath, new IOException("x")));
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
            QBTemplate.Services.StartupNotice.SaveFailure(new SettingSaveException(SettingPath, new IOException("x"))));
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
