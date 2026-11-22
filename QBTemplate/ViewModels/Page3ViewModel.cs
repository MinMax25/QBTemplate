using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libQBAvalonia.Attributes;
using libQBAvalonia.DialogServices;
using QBTemplate.Contracts.Services;
using QBTemplate.Views;

namespace QBTemplate.ViewModels;

[DIPage<Page3>]
public partial class Page3ViewModel : ViewModelBase
{
    #region Fields

    private readonly IDialogService _dialog;

    [ObservableProperty]
    private string result = string.Empty;

    #endregion

    #region ctor

    public Page3ViewModel(IDialogService dialog)
    {
        _dialog = dialog;
    }

    #endregion

    #region Methods

    #region Command

    [RelayCommand]
    private async Task ShowInformationAsync()
    {
        await _dialog.ShowInformationAsync(Resources.Sample_MessageText);
        Result = Resources.Button_OK;
    }

    [RelayCommand]
    private async Task ShowAlertAsync()
    {
        await _dialog.ShowAlertAsync(Resources.Sample_MessageText);
        Result = Resources.Button_OK;
    }

    [RelayCommand]
    private async Task ShowErrorAsync()
    {
        await _dialog.ShowErrorAsync(Resources.Sample_MessageText);
        Result = Resources.Button_OK;
    }

    [RelayCommand]
    private async Task ShowWarningAsync()
    {
        var answer = await _dialog.ShowWarningAsync(Resources.Sample_MessageText);
        Result = answer == true ? Resources.Button_OK : Resources.Button_Cancel;
    }

    [RelayCommand]
    private async Task ShowConfirmAsync()
    {
        var answer = await _dialog.ShowConfirmAsync(Resources.Sample_MessageText);
        Result = answer == true ? Resources.Button_Yes : Resources.Button_No;
    }

    [RelayCommand]
    private async Task OpenFileAsync()
    {
        var path = await _dialog.ShowOpenFileDialog(Resources.Common_OpenFile);
        if (!string.IsNullOrEmpty(path))
        {
            Result = path;
        }
    }

    [RelayCommand]
    private async Task SaveFileAsync()
    {
        var path = await _dialog.ShowSaveFileDialog(Resources.Common_SaveFile);
        if (!string.IsNullOrEmpty(path))
        {
            Result = path;
        }
    }

    [RelayCommand]
    private async Task SelectFolderAsync()
    {
        var path = await _dialog.ShowSelectFolderDialog(Resources.Sample_SelectFolder);
        if (!string.IsNullOrEmpty(path))
        {
            Result = path;
        }
    }

    #endregion

    #endregion
}
