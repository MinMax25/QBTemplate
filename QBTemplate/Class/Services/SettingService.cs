using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using libQBAvalonia.Attributes;
using libQBAvalonia.Enums;
using libQBAvalonia.Settings;
using QBTemplate.Class.Enums;
using QBTemplate.Services;

namespace QBTemplate.Class.Services
{
    [DISingleton<ISettingService>]
    public partial class SettingService : ObservableObject, ISettingService
    {
        #region Fields

        // 設定の永続化を担うストア
        private readonly ISettingStore<AppSettings> SettingStore;

        // テーマの切り替えを管理するサービス
        private readonly IThemeSelectorService ThemeSelector;

        // 言語設定が不正なときに戻す既定の言語
        public const string DefaultLanguage = "en-US";

        // Loadが正常に完了したか。完了前のSaveで原本を上書きしないための判定に使う
        private bool isLoaded;

        // ベーステーマ (Dark/Light)
        [ObservableProperty]
        private BaseTheme baseTheme = BaseTheme.Dark;

        // テーマのアクセントカラー名
        [ObservableProperty]
        private string themeColor = "Steel";

        // アプリケーションの表示言語 (カルチャコード)
        [ObservableProperty]
        private string language = DefaultLanguage;

        // 起動時に表示する初期ページ
        [ObservableProperty]
        private Pages startUpPage = Pages.Page1;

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
            // 読み取り不能・バックアップ失敗は例外としてそのまま伝わり、isLoadedはfalseのままになる
            var result = SettingStore.Load();
            var settings = result.Settings;

            // 言語コードだけが不正な場合は、ほかの設定を維持したままen-USへ戻す。
            // 言語パックの有無(M-4)とは別に、コード自体が文化名として成立するかだけを見る
            // コードが有効でも、アプリで利用できない言語(無効化した外部言語パック等)はen-USへ戻す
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

        // 言語コードが、実在する文化名または登録済みの言語パックのコードか。
        // アプリで利用できるか(IsAvailableLanguage)とは区別する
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

        // 内蔵言語または検証済みの外部言語パックとして、アプリで利用できる言語か
        public static bool IsAvailableLanguage(string languageCode)
        {
            return libQBAvalonia.Localization.LocalizationManager.Instance.AvailableLanguages
                .Any(l => string.Equals(l.Code, languageCode, StringComparison.OrdinalIgnoreCase));
        }

        // 指定カルチャを各Resxおよびスレッドカルチャへ反映し、LocalizationManager経由で
        // Bindingしている全UI要素へ即時反映する。
        // SetCultureの通知(PropertyChanged)はBindingを同期的に再評価させるため、
        // 通知が飛ぶ前に各静的Cultureとスレッドカルチャを設定し終えておく必要がある。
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
            // 読み込みに失敗(または未実施)の状態で保存すると、既定値で原本を上書きしてしまう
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
}
