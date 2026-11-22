using Avalonia.Controls;

namespace QBTemplate.Contracts.Views;

public interface IShellWindow
{
    Panel GetEnabledPageHost();

    ContentControl GetDisabledPageHost();

    void ShowWindow();

    void ActivateWindow();

    void CloseWindow();
}
