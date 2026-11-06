using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using libQBAvalonia.Attributes;
using libQBAvalonia.Enums;

namespace QBTemplate.Services
{
    [DISingleton<IThemeSelectorService>]
    public class ThemeSelectorService : IThemeSelectorService
    {
        // 選択可能なアクセントカラー。名前は設定ファイル(Setting.toml)へ保存される
        public static IReadOnlyDictionary<string, Color> AccentColors { get; } = new Dictionary<string, Color>
        {
            ["Steel"] = Color.Parse("#647687"),
            ["Blue"] = Color.Parse("#0078D7"),
            ["Cyan"] = Color.Parse("#00B7C3"),
            ["Teal"] = Color.Parse("#008272"),
            ["Green"] = Color.Parse("#107C10"),
            ["Lime"] = Color.Parse("#8CBD18"),
            ["Yellow"] = Color.Parse("#FFB900"),
            ["Orange"] = Color.Parse("#F7630C"),
            ["Red"] = Color.Parse("#E81123"),
            ["Pink"] = Color.Parse("#E3008C"),
            ["Purple"] = Color.Parse("#881798"),
            ["Indigo"] = Color.Parse("#6B69D6"),
        };

        private const double AccentOpacity = 0.8;

        private const double GroupRowOpacity = 0.2;

        private static readonly Color DarkBackground = Color.Parse("#252525");

        private static readonly Color LightBackground = Colors.White;

        private static readonly Color NavPaneColor = Color.Parse("#444444");

        #region Methods

        // アプリケーションのテーマ（Dark/Light）とアクセントカラーを変更
        public void SetTheme(BaseTheme theme, string colorname)
        {
            var application = Application.Current;
            if (application == null)
            {
                return;
            }

            application.RequestedThemeVariant = theme == BaseTheme.Dark ? ThemeVariant.Dark : ThemeVariant.Light;

            if (colorname == null || !AccentColors.TryGetValue(colorname, out var color))
            {
                return;
            }

            var fluent = application.Styles.OfType<FluentTheme>().FirstOrDefault();
            if (fluent == null)
            {
                return;
            }

            // WPF版(MahApps.Metro)の配色に合わせる。MahApps.Metroのアクセントは、背景に80%で重ねた色として描画される
            fluent.Palettes[ThemeVariant.Light] = CreatePalette(color, LightBackground);
            fluent.Palettes[ThemeVariant.Dark] = CreatePalette(color, DarkBackground);
            SetGroupRowBackground(application, ThemeVariant.Light, color, LightBackground);
            SetGroupRowBackground(application, ThemeVariant.Dark, color, DarkBackground);

            // ナビゲーションペインはテーマに関わらず暗いグレーで、選択項目はその上にアクセントを80%で重ねる
            application.Resources["QBNavPaneBackground"] = new SolidColorBrush(NavPaneColor);
            application.Resources["QBNavSelectedBackground"] = new SolidColorBrush(Blend(color, NavPaneColor, AccentOpacity));
        }

        // DataGridのグループ行の色。MahApps.Metroと同様に、アクセントを20%で背景へ重ねた色にする
        private static void SetGroupRowBackground(Application application, ThemeVariant variant, Color accent, Color background)
        {
            if (application.Resources.ThemeDictionaries.TryGetValue(variant, out var dictionary) && dictionary is ResourceDictionary resources)
            {
                resources["QBGroupRowBackground"] = new SolidColorBrush(Blend(accent, background, GroupRowOpacity));
            }
        }

        private static ColorPaletteResources CreatePalette(Color accent, Color background)
        {
            return new ColorPaletteResources
            {
                Accent = Blend(accent, background, AccentOpacity),
                RegionColor = background,
            };
        }

        // foregroundをopacityでbackgroundへ重ねた色を返す
        private static Color Blend(Color foreground, Color background, double opacity)
        {
            byte Mix(byte f, byte b) => (byte)Math.Round((f * opacity) + (b * (1 - opacity)));

            return Color.FromRgb(Mix(foreground.R, background.R), Mix(foreground.G, background.G), Mix(foreground.B, background.B));
        }

        #endregion
    }
}
