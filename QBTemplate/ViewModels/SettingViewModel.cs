using Avalonia.Media;
using libQBAvalonia.Attributes;
using libQBAvalonia.Localization;
using QBTemplate.Class;
using QBTemplate.Class.Services;
using QBTemplate.Services;
using QBTemplate.Views;

namespace QBTemplate.ViewModels
{
    [DIUserControl<SettingPage>]
    public partial class SettingViewModel : ViewModelBase
    {
        #region Properties

        // 設定サービスへの参照
        public ISettingService Setting
        {
            get
            {
                return SettingService;
            }
        }

        // 言語コンボの選択値。ComboBoxは選択の再構築中にnullや見出し項目の空文字を書き込むことがあるため、
        // それらは設定へ反映せず、通知を出してコンボの選択を現在の言語へ戻す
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

        // 利用可能なアクセントカラーのリスト
        public Dictionary<string, Brush> AccentColors { get; set; }

        // 外部言語パックの表示名を、LocalizationManagerの自動生成(CultureInfo.NativeName)から
        // アプリ指定の表記へ上書きするためのテーブル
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

        // 組み込み言語の固定表示順
        private static readonly string[] BuiltInOrder = { "ja-JP", "en-US" };

        // 利用可能な言語のリスト(「組み込み言語」見出し → 組み込み言語 → 「言語パック」見出し → 外部言語パック)
        // ComboBoxのItemsSourceにはLanguageInfoに加え、グループ見出しを表すLanguageGroupHeaderItemが混在する。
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

        public SettingViewModel(IDIContainer diContainer)
            : base(diContainer)
        {
            AccentColors = ThemeSelectorService.AccentColors
                .OrderBy(x => x.Key, StringComparer.Ordinal)
                .ToDictionary(x => x.Key, x => (Brush)new SolidColorBrush(x.Value));
        }

        #endregion
    }
}
