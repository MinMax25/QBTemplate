using Avalonia.Controls;

namespace QBTemplate.Contracts.Views;

public interface IShellWindow
{
    Panel GetEnabledPageHost();

    ContentControl GetDisabledPageHost();

    void ShowWindow();

    void CloseWindow();
}
