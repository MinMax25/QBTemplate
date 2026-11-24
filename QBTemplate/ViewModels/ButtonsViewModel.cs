using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using libQBAvalonia.Attributes;
using QBTemplate.Views;

namespace QBTemplate.ViewModels;

[DIPage<Buttons>(CacheMode = PageCacheMode.Enabled)]
public partial class ButtonsViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CountCommand))]
    private bool isCountingEnabled;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ClearCommand))]
    private int countValue;

    [RelayCommand(CanExecute = nameof(IsCountingEnabled))]
    private void Count()
    {
        CountValue++;
    }

    [RelayCommand(CanExecute = nameof(CanClear))]
    private void Clear()
    {
        CountValue = 0;
    }

    private bool CanClear() => CountValue > 0;
}
