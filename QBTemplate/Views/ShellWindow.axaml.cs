using Avalonia.Controls;
using QBTemplate.Contracts.Views;
using QBTemplate.ViewModels;

namespace QBTemplate.Views
{
    public partial class ShellWindow
        : Window
        , IShellWindow
    {
        public ShellWindow()
        {
            InitializeComponent();
        }

        public ShellWindow(ShellViewModel viewModel)
            : this()
        {
            DataContext = viewModel;
        }

        public Panel GetEnabledPageHost() => EnabledPageHost;

        public ContentControl GetDisabledPageHost() => DisabledPageHost;

        public void ShowWindow() => Show();

        public void CloseWindow() => Close();
    }
}
