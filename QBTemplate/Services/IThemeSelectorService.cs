using libQBAvalonia.Enums;

namespace QBTemplate.Services
{
    public interface IThemeSelectorService
    {
        void SetTheme(BaseTheme theme, string colorname);
    }
}
