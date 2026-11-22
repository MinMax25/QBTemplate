using libQBAvalonia.Enums;

namespace QBTemplate.Contracts.Services;

public interface IThemeSelectorService
{
    void SetTheme(BaseTheme theme, string colorname);
}
