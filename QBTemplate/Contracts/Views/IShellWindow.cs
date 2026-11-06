using Avalonia.Controls;

namespace QBTemplate.Contracts.Views
{
    public interface IShellWindow
    {
        ContentControl GetNavigationHost();

        void ShowWindow();

        void CloseWindow();
    }
}
