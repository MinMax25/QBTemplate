using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using libQBAvalonia.Attributes;
using libQBAvalonia.Enums;
using QBTemplate.Contracts.Services;

namespace QBTemplate.Services;

[DISingleton<IThemeSelectorService>]
public class ThemeSelectorService : IThemeSelectorService
{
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

    #region Methods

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

        application.Resources["QBNavSelectedBackground"] = new SolidColorBrush(Color.FromArgb(55, color.R, color.G, color.B));

        fluent.Palettes[ThemeVariant.Light] = new ColorPaletteResources { Accent = color };
        fluent.Palettes[ThemeVariant.Dark] = new ColorPaletteResources { Accent = color };
    }

    #endregion
}
