using System.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libQBAvalonia.Attributes;
using libQBAvalonia.DialogServices;
using libQBAvalonia.Localization;
using QBTemplate.Views;

namespace QBTemplate.ViewModels;

[DIPage<Dialogs>]
public partial class DialogsViewModel : ViewModelBase
{
    #region Fields

    private readonly IDialogService _dialog;

    private string _resultKey = string.Empty;
    private string _selectedPath = string.Empty;

    public string Result => string.IsNullOrEmpty(_resultKey)
        ? _selectedPath
        : LocalizationManager.Instance[$"QBTemplate.Resources.{_resultKey}"]
            ?? QBTemplate.Resources.ResourceManager.GetString(_resultKey)
            ?? string.Empty;

    #endregion

    #region ctor

    public DialogsViewModel(IDialogService dialog)
    {
        _dialog = dialog;
        LocalizationManager.Instance.PropertyChanged += OnLocalizationChanged;
    }

    #endregion

    #region Methods

    #region Command

    [RelayCommand]
    private async Task ShowInformationAsync()
    {
        await _dialog.ShowInformationAsync(Resources.Sample_MessageText);
        SetResult(nameof(Resources.Button_OK));
    }

    [RelayCommand]
    private async Task ShowAlertAsync()
    {
        await _dialog.ShowAlertAsync(Resources.Sample_MessageText);
        SetResult(nameof(Resources.Button_OK));
    }

    [RelayCommand]
    private async Task ShowErrorAsync()
    {
        await _dialog.ShowErrorAsync(Resources.Sample_MessageText);
        SetResult(nameof(Resources.Button_OK));
    }

    [RelayCommand]
    private async Task ShowWarningAsync()
    {
        var answer = await _dialog.ShowWarningAsync(Resources.Sample_MessageText);
        SetResult(answer == true ? nameof(Resources.Button_OK) : nameof(Resources.Button_Cancel));
    }

    [RelayCommand]
    private async Task ShowConfirmAsync()
    {
        var answer = await _dialog.ShowConfirmAsync(Resources.Sample_MessageText);
        SetResult(answer == true ? nameof(Resources.Button_Yes) : nameof(Resources.Button_No));
    }

    [RelayCommand]
    private async Task ShowCustomDialogAsync()
    {
        var options = GenericDialogOptions.Create(DialogType.Confirm, Resources.Sample_MessageText, Resources.Sample_CustomDialog);
        options.OkButtonText = Resources.Button_OK;
        options.CancelButtonText = Resources.Button_Cancel;
        var answer = await _dialog.ShowGenericDialogAsync(options);
        SetResult(answer == true ? nameof(Resources.Button_OK) : nameof(Resources.Button_Cancel));
    }

    [RelayCommand]
    private async Task ShowUnsavedChangesAsync()
    {
        var warning = GenericDialogOptions.Create(
            DialogType.Warning, Resources.Sample_UnsavedMessage, Resources.Sample_UnsavedTitle);
        var answer = await _dialog.ShowThreeButtonDialogAsync(new ThreeButtonDialogOptions
        {
            Title = warning.Title,
            Message = warning.Message,
            Icon = warning.Icon,
            IconColor = warning.IconColor,
            FirstButtonText = Resources.Sample_SaveChanges,
            SecondButtonText = Resources.Sample_DiscardChanges,
            ThirdButtonText = Resources.Button_Cancel,
            ButtonOrder = [ThreeButtonDialogResult.First, ThreeButtonDialogResult.Second, ThreeButtonDialogResult.Third],
            DefaultButton = ThreeButtonDialogResult.First
        });

        SetResult(answer switch
        {
            ThreeButtonDialogResult.First => nameof(Resources.Sample_SaveChanges),
            ThreeButtonDialogResult.Second => nameof(Resources.Sample_DiscardChanges),
            ThreeButtonDialogResult.Third => nameof(Resources.Button_Cancel),
            _ => throw new ArgumentOutOfRangeException(nameof(answer))
        });
    }

    [RelayCommand]
    private async Task OpenFileAsync()
    {
        var path = await _dialog.ShowOpenFileDialog(Resources.Common_OpenFile);
        SetResult(string.IsNullOrEmpty(path) ? nameof(Resources.Button_Cancel) : string.Empty, path ?? string.Empty);
    }

    [RelayCommand]
    private async Task SaveFileAsync()
    {
        var path = await _dialog.ShowSaveFileDialog(Resources.Common_SaveFile);
        SetResult(string.IsNullOrEmpty(path) ? nameof(Resources.Button_Cancel) : string.Empty, path ?? string.Empty);
    }

    [RelayCommand]
    private async Task SelectFolderAsync()
    {
        var path = await _dialog.ShowSelectFolderDialog(Resources.Sample_SelectFolder);
        SetResult(string.IsNullOrEmpty(path) ? nameof(Resources.Button_Cancel) : string.Empty, path ?? string.Empty);
    }

    #endregion

    private void SetResult(string resourceKey, string path = "")
    {
        _resultKey = resourceKey;
        _selectedPath = path;
        OnPropertyChanged(nameof(Result));
    }

    private void OnLocalizationChanged(object sender, PropertyChangedEventArgs e)
    {
        OnPropertyChanged(nameof(Result));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            LocalizationManager.Instance.PropertyChanged -= OnLocalizationChanged;
        }

        base.Dispose(disposing);
    }

    #endregion
}
