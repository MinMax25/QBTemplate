using Avalonia;
using Avalonia.Controls;
using QBTemplate.Contracts.Views;
using QBTemplate.ViewModels;

namespace QBTemplate.Views;

public partial class ShellWindow
    : Window
    , IShellWindow
{
    // 最小化から復元するときに最大化を維持するため、最小化前の状態を覚えておく
    private WindowState _restoreState = WindowState.Normal;

    public ShellWindow()
    {
        InitializeComponent();
    }

    public ShellWindow(ShellViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == WindowStateProperty && change.NewValue is WindowState state && state != WindowState.Minimized)
        {
            _restoreState = state;
        }
    }

    public Panel GetEnabledPageHost() => EnabledPageHost;

    public ContentControl GetDisabledPageHost() => DisabledPageHost;

    public void ShowWindow() => Show();

    public void ActivateWindow()
    {
        if (!IsVisible)
        {
            Show();
        }

        if (WindowState == WindowState.Minimized)
        {
            WindowState = _restoreState;
        }

        Activate();
    }

    public void CloseWindow() => Close();
}
