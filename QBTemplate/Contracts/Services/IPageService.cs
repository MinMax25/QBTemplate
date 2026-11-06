using Avalonia.Controls;

namespace QBTemplate.Contracts.Services
{
    public interface IPageService
    {
        Type GetPageType(string key);

        Control GetPage(string key);
    }
}
