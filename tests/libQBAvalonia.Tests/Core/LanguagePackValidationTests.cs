using System.Globalization;
using System.Security.Cryptography;
using libQBAvalonia.Localization;
using Xunit;
using QBTemplate.Models;
using QBTemplate.Services;

namespace libQBAvalonia.Tests;

public sealed class LanguagePackValidationTests : IDisposable
{
    private const string Group = "QBTemplate.Resources";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "QBLanguagePackTests", Guid.NewGuid().ToString("N"));

    private readonly string _languages;

    private readonly CultureInfo _originalCulture = Thread.CurrentThread.CurrentCulture;

    private readonly CultureInfo _originalUiCulture = Thread.CurrentThread.CurrentUICulture;

    public LanguagePackValidationTests()
    {
        _languages = Path.Combine(_root, "Languages");
        Directory.CreateDirectory(_languages);
        LocalizationManager.Instance.RegisterResourceManager(Group, QBTemplate.Resources.ResourceManager);
    }

    public void Dispose()
    {
        LocalizationManager.Instance.Initialize(Path.Combine(_root, "none"));
        LocalizationManager.Instance.SetCulture("en-US");
        QBTemplate.Resources.Culture = new CultureInfo("en-US");
        Thread.CurrentThread.CurrentCulture = _originalCulture;
        Thread.CurrentThread.CurrentUICulture = _originalUiCulture;

        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static string Resx(params (string Name, string Value)[] entries)
    {
        var body = string.Concat(entries.Select(e => $"  <data name=\"{e.Name}\" xml:space=\"preserve\">\n    <value>{e.Value}</value>\n  </data>\n"));
        return $"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<root>\n{body}</root>\n";
    }

    private string WritePack(string folder, string file, string content)
    {
        var dir = Path.Combine(_languages, folder);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, file);
        File.WriteAllText(path, content);
        return path;
    }

    private static LocalizationManager Initialize(string languages)
    {
        var manager = LocalizationManager.Instance;
        manager.Initialize(languages);
        return manager;
    }

    private static bool IsAvailable(LocalizationManager manager, string code) =>
        manager.AvailableLanguages.Any(l => l.Code == code);

    #region 読み込み

    [Fact]
    public void ValidPack_IsRegisteredAndNoErrorIsReported()
    {
        WritePack("fr-FR", "QBTemplate.Resources.resx", Resx(("Title_TextInput", "Tableau de bord")));

        var manager = Initialize(_languages);

        Assert.True(IsAvailable(manager, "fr-FR"));
        Assert.Empty(manager.LanguagePackErrors);
    }

    [Fact]
    public void NoLanguagesFolder_StartsNormally_WithOnlyBuiltInLanguages()
    {
        var manager = Initialize(Path.Combine(_root, "missing"));

        Assert.Equal(["en-US", "ja-JP"], manager.AvailableLanguages.Select(l => l.Code).ToArray());
        Assert.Empty(manager.LanguagePackErrors);
    }

    [Fact]
    public void EmptyLanguagesFolder_ReportsNothing()
    {
        var manager = Initialize(_languages);

        Assert.Equal(2, manager.AvailableLanguages.Count);
        Assert.Empty(manager.LanguagePackErrors);
    }

    #endregion

    #region 検証

    [Fact]
    public void BrokenXml_IsDetectedAndThePackIsDisabled()
    {
        var file = WritePack("fr-FR", "QBTemplate.Resources.resx", "<root><data name=\"A\"><value>x</value>");

        var manager = Initialize(_languages);

        var error = Assert.Single(manager.LanguagePackErrors);
        Assert.Equal("fr-FR", error.FolderName);
        Assert.Equal(file, error.Path);
        Assert.Contains("Invalid XML", error.Reason);
        Assert.False(IsAvailable(manager, "fr-FR"));
    }

    [Theory]
    [InlineData("<?xml version=\"1.0\"?><other><data name=\"A\"><value>x</value></data></other>", "root")]
    [InlineData("<root><data><value>x</value></data></root>", "name")]
    [InlineData("<root><data name=\"A\"></data></root>", "value")]
    [InlineData("<root><data name=\"A\"><value>x</value></data><data name=\"A\"><value>y</value></data></root>", "duplicated")]
    [InlineData("<root><data name=\"A\" type=\"System.Byte[]\"><value>x</value></data></root>", "type")]
    public void WellFormedXmlThatIsNotAUsableResx_IsDetected(string content, string reasonPart)
    {
        WritePack("fr-FR", "QBTemplate.Resources.resx", content);

        var manager = Initialize(_languages);

        var error = Assert.Single(manager.LanguagePackErrors);
        Assert.Contains(reasonPart, error.Reason);
        Assert.False(IsAvailable(manager, "fr-FR"));
    }

    [Fact]
    public void DtdIsRejected()
    {
        WritePack("fr-FR", "QBTemplate.Resources.resx",
            "<?xml version=\"1.0\"?><!DOCTYPE root [<!ENTITY e \"x\">]><root><data name=\"A\"><value>&e;</value></data></root>");

        var manager = Initialize(_languages);

        Assert.Single(manager.LanguagePackErrors);
        Assert.False(IsAvailable(manager, "fr-FR"));
    }

    [Fact]
    public void InvalidCultureFolder_IsDetectedAndNotRegistered()
    {
        WritePack("not-a-culture!", "QBTemplate.Resources.resx", Resx(("A", "x")));

        var manager = Initialize(_languages);

        var error = Assert.Single(manager.LanguagePackErrors);
        Assert.Equal("not-a-culture!", error.FolderName);
        Assert.Contains("culture", error.Reason);
        Assert.Equal(["en-US", "ja-JP"], manager.AvailableLanguages.Select(l => l.Code).ToArray());
    }

    [Fact]
    public void LockedFile_IsReportedAsAnIoErrorWithoutStoppingStartup()
    {
        var file = WritePack("fr-FR", "QBTemplate.Resources.resx", Resx(("A", "x")));
        WritePack("de-DE", "QBTemplate.Resources.resx", Resx(("A", "y")));

        using var locked = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None);
        var manager = Initialize(_languages);

        var error = Assert.Single(manager.LanguagePackErrors);
        Assert.Equal("fr-FR", error.FolderName);
        Assert.Equal(file, error.Path);
        Assert.False(IsAvailable(manager, "fr-FR"));
        Assert.True(IsAvailable(manager, "de-DE"));
    }

    #endregion

    #region パック単位の無効化

    [Fact]
    public void OneBadFile_DisablesTheWholePack_WithoutPartialLoading()
    {
        WritePack("fr-FR", "QBTemplate.Resources.resx", Resx(("Title_TextInput", "Tableau de bord")));
        var bad = WritePack("fr-FR", "Other.Resources.resx", "<root><data");

        var manager = Initialize(_languages);
        manager.SetCulture("fr-FR");

        var error = Assert.Single(manager.LanguagePackErrors);
        Assert.Equal(bad, error.Path);
        Assert.False(IsAvailable(manager, "fr-FR"));
         
        Assert.False(manager.TryGetOverride(Group + ".Title_TextInput", out _));
    }

    [Fact]
    public void BadAndGoodPacks_Mixed_GoodPackIsStillUsable_AndBuiltInsAreUnaffected()
    {
        WritePack("fr-FR", "QBTemplate.Resources.resx", "<root><data");
        WritePack("de-DE", "QBTemplate.Resources.resx", Resx(("Title_TextInput", "Armaturenbrett")));

        var manager = Initialize(_languages);
        manager.SetCulture("de-DE");

        Assert.False(IsAvailable(manager, "fr-FR"));
        Assert.True(IsAvailable(manager, "de-DE"));
        Assert.True(IsAvailable(manager, "en-US"));
        Assert.True(IsAvailable(manager, "ja-JP"));
        Assert.Equal("Armaturenbrett", manager.Require<QBTemplate.Resources>("Title_TextInput"));
    }

    [Fact]
    public void MultipleBadPacks_AllFailuresAreCollected()
    {
        WritePack("fr-FR", "QBTemplate.Resources.resx", "<root><data");
        WritePack("es-ES", "QBTemplate.Resources.resx", "<other/>");
        WritePack("bad_code", "QBTemplate.Resources.resx", Resx(("A", "x")));
        WritePack("de-DE", "QBTemplate.Resources.resx", Resx(("A", "x")));

        var manager = Initialize(_languages);

        Assert.Equal(["bad_code", "es-ES", "fr-FR"], manager.LanguagePackErrors.Select(e => e.FolderName).Order().ToArray());
        Assert.True(IsAvailable(manager, "de-DE"));
    }

    [Fact]
    public void BadPackFiles_AreLeftUntouched()
    {
        var broken = WritePack("fr-FR", "Broken.resx", "<root><data");
        var good = WritePack("fr-FR", "QBTemplate.Resources.resx", Resx(("A", "x")));
        var invalidFolder = WritePack("bad_code", "QBTemplate.Resources.resx", Resx(("A", "x")));
        string[] files = [broken, good, invalidFolder];
        var before = files.Select(f => (f, Hash: Hash(f))).ToArray();
        var entriesBefore = Directory.GetFileSystemEntries(_languages, "*", SearchOption.AllDirectories).Order().ToArray();

        Initialize(_languages);

        Assert.Equal(entriesBefore, Directory.GetFileSystemEntries(_languages, "*", SearchOption.AllDirectories).Order().ToArray());
        foreach (var (file, hash) in before)
        {
            Assert.Equal(hash, Hash(file));
        }
    }

    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    [Fact]
    public void ReInitialize_ClearsPreviousFailures()
    {
        var file = WritePack("fr-FR", "QBTemplate.Resources.resx", "<root><data");
        Assert.Single(Initialize(_languages).LanguagePackErrors);

        File.WriteAllText(file, Resx(("A", "x")));
        var manager = Initialize(_languages);

        Assert.Empty(manager.LanguagePackErrors);
        Assert.True(IsAvailable(manager, "fr-FR"));
    }

    #endregion

    #region 翻訳キー不足と動的切り替え

    [Fact]
    public void MissingKeysInAValidPack_FallBackToTheBuiltInResources()
    {
        WritePack("de-DE", "QBTemplate.Resources.resx", Resx(("Title_TextInput", "Armaturenbrett")));
        var manager = Initialize(_languages);

        manager.SetCulture("de-DE");

        Assert.Empty(manager.LanguagePackErrors);
        Assert.True(IsAvailable(manager, "de-DE"));
        Assert.Equal("Armaturenbrett", manager.Require<QBTemplate.Resources>("Title_TextInput"));
        var builtIn = QBTemplate.Resources.ResourceManager.GetString("Title_Collections", new CultureInfo("de-DE"));
        Assert.Equal(builtIn, manager.Require<QBTemplate.Resources>("Title_Collections"));
    }

    [Fact]
    public void BuiltInLanguages_StillWork_AndCultureSwitchingIsDynamic()
    {
        WritePack("fr-FR", "QBTemplate.Resources.resx", "<root><data");
        var manager = Initialize(_languages);
        var raised = 0;
        manager.PropertyChanged += (_, _) => raised++;

        manager.SetCulture("ja-JP");
        var ja = manager.Require<QBTemplate.Resources>("Title_TextInput");
        manager.SetCulture("en-US");
        var en = manager.Require<QBTemplate.Resources>("Title_TextInput");

        Assert.NotEqual(ja, en);
        Assert.Equal(2, raised);
    }

    #endregion

    #region 内蔵言語と同じコード・空のパック

    [Theory]
    [InlineData("en-US")]
    [InlineData("ja-JP")]
    [InlineData("EN-us")]
    [InlineData("JA-jp")]
    public void PackWithABuiltInCode_IsRejected_NotDuplicated_AndDoesNotOverrideTheBuiltInTranslation(string folder)
    {
        var file = WritePack(folder, "QBTemplate.Resources.resx", Resx(("Title_TextInput", "HIJACKED")));
        var before = Hash(file);
        var manager = Initialize(_languages);

        var error = Assert.Single(manager.LanguagePackErrors);
        Assert.Equal(folder, error.FolderName);
        Assert.Equal(Path.Combine(_languages, folder), error.Path);
        Assert.Contains("built in", error.Reason);

        Assert.Equal(["en-US", "ja-JP"], manager.AvailableLanguages.Select(l => l.Code).ToArray());
        Assert.All(manager.AvailableLanguages, l => Assert.True(l.IsBuiltIn));

        manager.SetCulture("en-US");
        Assert.False(manager.TryGetOverride(Group + ".Title_TextInput", out _));
        Assert.NotEqual("HIJACKED", manager.Require<QBTemplate.Resources>("Title_TextInput"));
        manager.SetCulture("ja-JP");
        Assert.NotEqual("HIJACKED", manager.Require<QBTemplate.Resources>("Title_TextInput"));

        Assert.Equal(before, Hash(file));
    }

    [Fact]
    public void BuiltInCodePack_IsAggregatedIntoTheStartupNotice_AndOtherPacksAreUnaffected()
    {
        WritePack("en-US", "QBTemplate.Resources.resx", Resx(("A", "x")));
        WritePack("de-DE", "QBTemplate.Resources.resx", Resx(("A", "y")));
        var manager = Initialize(_languages);

        Assert.True(IsAvailable(manager, "de-DE"));
        var message = Flatten(StartupNotice.FromReport("Setting.toml", new SettingLoadReport(null, null, null, manager.LanguagePackErrors)));
        Assert.Contains("en-US", message);
        Assert.Contains("built in", message);
        Assert.DoesNotContain("de-DE", message);
    }

    [Fact]
    public void FolderWithoutAnyResx_IsIgnoredSilently()
    {
        Directory.CreateDirectory(Path.Combine(_languages, "fr-FR"));
        File.WriteAllText(Path.Combine(_languages, "fr-FR", "readme.txt"), "memo");
        WritePack("de-DE", "QBTemplate.Resources.resx", Resx(("A", "y")));

        var manager = Initialize(_languages);

        Assert.Empty(manager.LanguagePackErrors);
        Assert.False(IsAvailable(manager, "fr-FR"));
        Assert.True(IsAvailable(manager, "de-DE"));
        Assert.Null(StartupNotice.FromReport("Setting.toml", new SettingLoadReport(null, null, null, manager.LanguagePackErrors)));
    }

    [Fact]
    public void ResxWithoutAnyTranslationData_DisablesThePackWithAWarning()
    {
        var file = WritePack("fr-FR", "QBTemplate.Resources.resx", Resx());
        WritePack("fr-FR", "Other.Resources.resx", Resx());
        WritePack("de-DE", "QBTemplate.Resources.resx", Resx(("A", "y")));
        var before = Hash(file);

        var manager = Initialize(_languages);

        var error = Assert.Single(manager.LanguagePackErrors);
        Assert.Equal("fr-FR", error.FolderName);
        Assert.Equal(Path.Combine(_languages, "fr-FR"), error.Path);
        Assert.Contains("no translation data", error.Reason);
        Assert.False(IsAvailable(manager, "fr-FR"));
        Assert.True(IsAvailable(manager, "de-DE"));
        Assert.Equal(before, Hash(file));

        var message = Flatten(StartupNotice.FromReport("Setting.toml", new SettingLoadReport(null, null, null, manager.LanguagePackErrors)));
        Assert.Contains("fr-FR", message);
        Assert.Contains("no translation data", message);
    }

    [Fact]
    public void SomeEmptyResx_IsStillValid_WhenAnotherResxHasTranslationData()
    {
        WritePack("fr-FR", "Empty.Resources.resx", Resx());
        WritePack("fr-FR", "QBTemplate.Resources.resx", Resx(("Title_TextInput", "Tableau de bord")));

        var manager = Initialize(_languages);
        manager.SetCulture("fr-FR");

        Assert.Empty(manager.LanguagePackErrors);
        Assert.True(IsAvailable(manager, "fr-FR"));
        Assert.Equal("Tableau de bord", manager.Require<QBTemplate.Resources>("Title_TextInput"));
    }

    [Fact]
    public void MalformedResx_StillDisablesThePack_EvenWhenOtherFilesAreEmpty()
    {
        WritePack("fr-FR", "Empty.Resources.resx", Resx());
        WritePack("fr-FR", "Broken.Resources.resx", "<root><data");

        var manager = Initialize(_languages);

        var error = Assert.Single(manager.LanguagePackErrors);
        Assert.Contains("Invalid XML", error.Reason);
        Assert.False(IsAvailable(manager, "fr-FR"));
    }

    [Fact]
    public void SavedLanguageOfAnEmptyPack_FallsBackToEnUs_WithThePackFailureExplained()
    {
        WritePack("fr-FR", "QBTemplate.Resources.resx", Resx());
        Initialize(_languages);
        File.WriteAllText(SettingPath, "ThemeColor = \"Red\"\nLanguage = \"fr-FR\"\n");
        var service = CreateService();

        var report = service.Load();

        Assert.Equal("en-US", service.Language);
        Assert.Equal("Red", service.ThemeColor);
        var message = Flatten(StartupNotice.FromReport(SettingPath, report));
        Assert.Contains("language pack that could not be loaded", message);
        Assert.Contains("no translation data", message);
    }

    #endregion

    #region 起動後の警告と設定言語との連携

    private string SettingPath => Path.Combine(_root, "Setting.toml");

    private SettingService CreateService() => new(new libQBAvalonia.Settings.TomlSettingStore<QBTemplate.Models.AppSettings>(SettingPath), null!);

    [Fact]
    public void Notice_MultipleBadPacks_AreAggregatedIntoOneMessage()
    {
        var fr = WritePack("fr-FR", "QBTemplate.Resources.resx", "<root><data");
        WritePack("bad_code", "QBTemplate.Resources.resx", Resx(("A", "x")));
        var manager = Initialize(_languages);
        manager.SetCulture("en-US");

        var message = Flatten(StartupNotice.FromReport("Setting.toml", new SettingLoadReport(null, null, null, manager.LanguagePackErrors)));

        Assert.NotNull(message);
        Assert.Contains("fr-FR", message);
        Assert.Contains("bad_code", message);
        Assert.Contains(fr, message);
        Assert.Contains("Invalid XML", message);
        Assert.Contains("started normally", message);
        Assert.Contains("not changed", message);
    }

    [Fact]
    public void Notice_IsNull_WhenThereAreNoBadPacks()
    {
        WritePack("de-DE", "QBTemplate.Resources.resx", Resx(("A", "x")));
        var manager = Initialize(_languages);

        Assert.Null(StartupNotice.FromReport("Setting.toml", new SettingLoadReport(null, null, null, manager.LanguagePackErrors)));
        Assert.Null(StartupNotice.FromReport("Setting.toml", new SettingLoadReport(null, null)));
    }

    [Fact]
    public void Load_SavedLanguageOfADisabledPack_FallsBackToEnUsAndKeepsOtherSettings()
    {
        WritePack("fr-FR", "QBTemplate.Resources.resx", "<root><data");
        var manager = Initialize(_languages);
        File.WriteAllText(SettingPath, "BaseTheme = \"Light\"\nThemeColor = \"Red\"\nLanguage = \"fr-FR\"\nStartUpPage = \"Dialogs\"\n");
        var service = CreateService();

        var report = service.Load();

        Assert.Equal("en-US", service.Language);
        Assert.Equal(libQBAvalonia.Enums.BaseTheme.Light, service.BaseTheme);
        Assert.Equal("Red", service.ThemeColor);
        Assert.Equal(QBTemplate.Models.Pages.Dialogs, service.StartUpPage);
        Assert.Equal("fr-FR", report.UnavailableLanguage);
        Assert.False(report.IsLanguageInvalid);

        var message = Flatten(StartupNotice.FromReport(SettingPath, report));
        Assert.Contains("language pack that could not be loaded", message);
        Assert.Contains("Invalid XML", message);
        Assert.DoesNotContain("is not valid", message);
        Assert.Equal(1, CountOccurrences(message, "\"fr-FR\""));
    }

    [Fact]
    public void Load_InvalidSavedCodeThatMatchesABadFolder_IsExplainedOnceAsADisabledPack()
    {
        WritePack("bad_code", "QBTemplate.Resources.resx", Resx(("A", "x")));
        Initialize(_languages);
        File.WriteAllText(SettingPath, "Language = \"bad_code\"\n");

        var report = CreateService().Load();

        Assert.True(report.IsLanguageInvalid);
        var message = Flatten(StartupNotice.FromReport(SettingPath, report));
        Assert.Contains("language pack that could not be loaded", message);
        Assert.DoesNotContain("is not valid", message);
    }

    [Fact]
    public void Load_SavedLanguageWithoutAnyPack_FallsBackToEnUs_WithAnAccurateReason()
    {
        Initialize(_languages);
        File.WriteAllText(SettingPath, "Language = \"fr-FR\"\n");
        var service = CreateService();

        var report = service.Load();

        Assert.Equal("en-US", service.Language);
        var message = Flatten(StartupNotice.FromReport(SettingPath, report));
        Assert.Contains("is not available", message);
        Assert.DoesNotContain("language pack that could not be loaded", message);
    }

    [Fact]
    public void Load_SavedLanguageOfAValidExternalPack_IsApplied()
    {
        WritePack("de-DE", "QBTemplate.Resources.resx", Resx(("Title_TextInput", "Armaturenbrett")));
        Initialize(_languages);
        File.WriteAllText(SettingPath, "Language = \"de-DE\"\n");
        var service = CreateService();

        var report = service.Load();

        Assert.Equal("de-DE", service.Language);
        Assert.Null(StartupNotice.FromReport(SettingPath, report));
        Assert.Equal("Armaturenbrett", LocalizationManager.Instance.Require<QBTemplate.Resources>("Title_TextInput"));
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("ja-JP")]
    public void Load_SavedBuiltInLanguage_IsAppliedAsBefore(string code)
    {
        Initialize(_languages);
        File.WriteAllText(SettingPath, $"Language = \"{code}\"\n");
        var service = CreateService();

        var report = service.Load();

        Assert.Equal(code, service.Language);
        Assert.False(report.IsLanguageUnavailable);
        Assert.False(report.IsLanguageInvalid);
    }

    [Fact]
    public void IsAvailableLanguage_DistinguishesAValidCodeFromAnAvailableLanguage()
    {
        Initialize(_languages);

        Assert.True(SettingService.IsValidLanguageCode("fr-FR"));
        Assert.False(SettingService.IsAvailableLanguage("fr-FR"));
        Assert.True(SettingService.IsAvailableLanguage("ja-JP"));
        Assert.True(SettingService.IsAvailableLanguage("EN-us"));
    }

    // 本文と、見出し付きのパス項目をまとめて確認する
    private static string Flatten(QBTemplate.Models.NoticeContent content) =>
        string.Join('\n', content.Paths.Select(p => $"{p.Label}: {p.Path}").Prepend(content.Message));

    private static int CountOccurrences(string text, string part)
    {
        var count = 0;
        for (var i = text.IndexOf(part, StringComparison.Ordinal); i >= 0; i = text.IndexOf(part, i + part.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    #endregion
}
