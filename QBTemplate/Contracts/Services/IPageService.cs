using Avalonia.Controls;
using libQBAvalonia.Attributes;

namespace QBTemplate.Contracts.Services;

public interface IPageService
{
    Type GetPageType(string key);

    PageCacheMode GetCacheMode(string key);

    Control GetPage(string key);

    void Release(Control page);
}
