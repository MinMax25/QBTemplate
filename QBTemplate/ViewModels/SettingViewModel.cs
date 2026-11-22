using Avalonia.Media;
using libQBAvalonia.Attributes;
using libQBAvalonia.Localization;
using QBTemplate.Contracts.Services;
using QBTemplate.Services;
using QBTemplate.Views;

namespace QBTemplate.ViewModels;

[DIPage<SettingPage>]
public partial class SettingViewModel : ViewModelBase
{
    #region Fields

    private readonly ISettingService _settingService;

    #endregion

    #region Properties

    public ISettingService Setting
    {
        get
        {
            return _settingService;
        }
    }

    public string SelectedLanguageCode
    {
        get
        {
            return Setting.Language;
        }
        set
        {
            if (!string.IsNullOrEmpty(value))
            {
                Setting.Language = value;
            }

            OnPropertyChanged();
        }
    }

    public Dictionary<string, Brush> AccentColors { get; set; }

    private static readonly Dictionary<string, string> DisplayNameOverrides = new()
    {
        ["zh-TW"] = "繁體中文",
        ["zh-CN"] = "简体中文",
        ["ko-KR"] = "한국어",
        ["es-ES"] = "Español",
        ["pt-BR"] = "Português (Brasil)",
        ["de-DE"] = "Deutsch",
        ["fr-FR"] = "Français",
    };

    private static readonly string[] BuiltInOrder = { "ja-JP", "en-US" };

    public IReadOnlyList<object> AvailableLanguages
    {
        get
        {
            var languages = LocalizationManager.Instance.AvailableLanguages
                .Select(l =>
                {
                    return DisplayNameOverrides.TryGetValue(l.Code, out var name)
                        ? new LanguageInfo { Code = l.Code, DisplayName = name, IsBuiltIn = l.IsBuiltIn }
                        : l;
                })
                .ToList();

            var builtIn = BuiltInOrder
                .Select(code =>
                {
                    return languages.FirstOrDefault(l => l.Code == code);
                })
                .Where(l => l != null)
                .ToList();

            var external = languages
                .Where(l => l.IsBuiltIn == false)
                .OrderBy(l => l.DisplayName, StringComparer.Ordinal)
                .ToList();

            var result = new List<object>();

            if (builtIn.Count > 0)
            {
                result.Add(LanguageGroupHeaderItem.BuiltIn);
                result.AddRange(builtIn);
            }

            if (external.Count > 0)
            {
                result.Add(LanguageGroupHeaderItem.LanguagePacks);
                result.AddRange(external);
            }

            return result;
        }
    }

    #endregion

    #region ctor

    public SettingViewModel(ISettingService settingService)
    {
        _settingService = settingService;
        AccentColors = ThemeSelectorService.AccentColors
            .OrderBy(x => x.Key, StringComparer.Ordinal)
            .ToDictionary(x => x.Key, x => (Brush)new SolidColorBrush(x.Value));
    }

    #endregion
}
