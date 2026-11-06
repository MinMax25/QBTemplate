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

        // ベーステーマ (Dark/Light)
        [ObservableProperty]
        private BaseTheme baseTheme = BaseTheme.Dark;

        // テーマのアクセントカラー名
        [ObservableProperty]
        private string themeColor = "Steel";

        // アプリケーションの表示言語 (カルチャコード)
        [ObservableProperty]
        private string language = "en-US";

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

        public void Load()
        {
            var settings = SettingStore.Load();

            BaseTheme = settings.BaseTheme;
            ThemeColor = settings.ThemeColor;
            Language = settings.Language;
            StartUpPage = settings.StartUpPage;

            ApplyLanguage(Language);

            ThemeSelector?.SetTheme(BaseTheme, ThemeColor);
        }

        // 指定カルチャを各Resxおよびスレッドカルチャへ反映し、LocalizationManager経由で
        // Bindingしている全UI要素へ即時反映する。
        // SetCultureの通知(PropertyChanged)はBindingを同期的に再評価させるため、
        // 通知が飛ぶ前に各静的Cultureとスレッドカルチャを設定し終えておく必要がある。
        private static void ApplyLanguage(string cultureCode)
        {
            var culture = new CultureInfo(cultureCode);

            QBTemplate.Resources.Culture = culture;

            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;

            libQBAvalonia.Localization.LocalizationManager.Instance.SetCulture(cultureCode);
        }

        public void Save()
        {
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
