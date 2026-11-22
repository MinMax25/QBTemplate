using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libQBAvalonia.Attributes;
using libQBAvalonia.DialogServices;
using QBTemplate.Contracts.Services;
using QBTemplate.Models;
using QBTemplate.Views;

namespace QBTemplate.ViewModels;

[DIPage<Page1>(CacheMode = PageCacheMode.Enabled)]
public partial class Page1ViewModel : ViewModelBase
{
    #region Fields

    private readonly IDialogService _dialog;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ClearCommand))]
    private string name = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ClearCommand))]
    private string filePath = string.Empty;

    [ObservableProperty]
    private Pages selectedPage = Pages.Page1;

    [ObservableProperty]
    private bool isOptionEnabled;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ClearCommand))]
    private string optionDetail = string.Empty;

    [ObservableProperty]
    private bool isAscending = true;

    [ObservableProperty]
    private int volume = 64;

    #endregion

    #region Properties

    public IReadOnlyList<Pages> PageChoices { get; } = Enum.GetValues<Pages>();

    #endregion

    #region ctor

    public Page1ViewModel(IDialogService dialog)
    {
        _dialog = dialog;
    }

    #endregion

    #region Methods

    #region Command

    [RelayCommand]
    private async Task SelectFileAsync()
    {
        var selected = await _dialog.ShowOpenFileDialog(Resources.Common_OpenFile, path: FilePath);
        if (string.IsNullOrEmpty(selected))
        {
            return;
        }

        FilePath = selected;
    }

    [RelayCommand(CanExecute = nameof(CanClear))]
    private void Clear()
    {
        Name = string.Empty;
        FilePath = string.Empty;
        OptionDetail = string.Empty;
    }

    private bool CanClear()
    {
        return !string.IsNullOrEmpty(Name)
            || !string.IsNullOrEmpty(FilePath)
            || !string.IsNullOrEmpty(OptionDetail);
    }

    #endregion

    #endregion
}
