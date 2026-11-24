using CommunityToolkit.Mvvm.ComponentModel;
using libQBAvalonia.Attributes;
using QBTemplate.Views;

namespace QBTemplate.ViewModels;

[DIPage<Selection>(CacheMode = PageCacheMode.Enabled)]
public partial class SelectionViewModel : ViewModelBase
{
    [ObservableProperty]
    private int selectedOption;

    [ObservableProperty]
    private bool isOptionEnabled;

    [ObservableProperty]
    private string optionDetail = string.Empty;

    [ObservableProperty]
    private bool isAscending = true;

    [ObservableProperty]
    private int volume = 64;
}
