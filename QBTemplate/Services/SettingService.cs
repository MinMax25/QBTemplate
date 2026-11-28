using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using libQBAvalonia.Attributes;
using libQBAvalonia.Enums;
using libQBAvalonia.Settings;
using QBTemplate.Contracts.Services;
using QBTemplate.Models;
using QBTemplate.Services;

namespace QBTemplate.Services;

[DISingleton<ISettingService>]
public partial class SettingService : ObservableObject, ISettingService
{
    #region Fields

    private readonly ISettingStore<AppSettings> SettingStore;

    private readonly IThemeSelectorService ThemeSelector;

    public const string DefaultLanguage = "en-US";

    private bool isLoaded;

    [ObservableProperty]
    private BaseTheme baseTheme = BaseTheme.Dark;

    [ObservableProperty]
    private string themeColor = "Steel";

    [ObservableProperty]
    private string language = DefaultLanguage;

    [ObservableProperty]
    private Pages startUpPage = Pages.TextInput;

    #endregion

    #region ctor

    public SettingService(ISettingStore<AppSettings> settingStore, IThemeSelectorService themeSelectorService)
    {
        SettingStore = settingStore;
        ThemeSelector = themeSelectorService;
    }

    #endregion

    #region Methods

    #region Property Change Handler

    partial void OnBaseThemeChanged(BaseTheme value)
    {
        ThemeSelector?.SetTheme(value, ThemeColor);
    }

    partial void OnThemeColorChanged(string value)
    {
        ThemeSelector?.SetTheme(BaseTheme, value);
    }

    partial void OnLanguageChanged(string value)
    {
        ApplyLanguage(value);
    }

    #endregion

    #region General

    public SettingLoadReport Load()
    {
        var result = SettingStore.Load();
        var settings = result.Settings;

        string invalidLanguage = null;
        string unavailableLanguage = null;
        var language = settings.Language;
        if (!IsValidLanguageCode(language))
        {
            invalidLanguage = language;
            language = DefaultLanguage;
        }
        else if (!IsAvailableLanguage(language))
        {
            unavailableLanguage = language;
            language = DefaultLanguage;
        }
        else
        {
            language = NormalizeLanguageCode(language);
        }

        BaseTheme = settings.BaseTheme;
        ThemeColor = settings.ThemeColor;
        Language = language;
        StartUpPage = settings.StartUpPage;

        ApplyLanguage(Language);

        ThemeSelector?.SetTheme(BaseTheme, ThemeColor);

        isLoaded = true;

        return new SettingLoadReport(result.BackupPath, invalidLanguage, unavailableLanguage,
            libQBAvalonia.Localization.LocalizationManager.Instance.LanguagePackErrors);
    }

    public static bool IsValidLanguageCode(string languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return false;
        }

        if (libQBAvalonia.Localization.LocalizationManager.Instance.AvailableLanguages
            .Any(l => string.Equals(l.Code, languageCode, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        try
        {
            CultureInfo.GetCultureInfo(languageCode, predefinedOnly: true);
            return true;
        }
        catch (CultureNotFoundException)
        {
            return false;
        }
    }

    public static bool IsAvailableLanguage(string languageCode)
    {
        return libQBAvalonia.Localization.LocalizationManager.Instance.AvailableLanguages
            .Any(l => string.Equals(l.Code, languageCode, StringComparison.OrdinalIgnoreCase));
    }

    public static string NormalizeLanguageCode(string languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return DefaultLanguage;
        }

        var trimmed = languageCode.Trim();
        var available = libQBAvalonia.Localization.LocalizationManager.Instance.AvailableLanguages
            .FirstOrDefault(l => string.Equals(l.Code, trimmed, StringComparison.OrdinalIgnoreCase));
        if (available != null)
        {
            return available.Code;
        }

        try
        {
            return CultureInfo.GetCultureInfo(trimmed, predefinedOnly: true).Name;
        }
        catch (CultureNotFoundException)
        {
            return trimmed;
        }
    }

    public static void ApplyLanguage(string cultureCode)
    {
        var culture = new CultureInfo(cultureCode);

        QBTemplate.Resources.Culture = culture;

        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;

        libQBAvalonia.Localization.LocalizationManager.Instance.SetCulture(cultureCode);
    }

    public void Save()
    {
        if (!isLoaded)
        {
            return;
        }

        var settings = new AppSettings
        {
            BaseTheme = BaseTheme,
            ThemeColor = ThemeColor,
            Language = Language,
            StartUpPage = StartUpPage
        };

        SettingStore.Save(settings);
    }

    #endregion

    #region Dispose

    public void Dispose()
    {
    }

    #endregion

    #endregion
}
