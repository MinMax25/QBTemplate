using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libQBAvalonia.Attributes;
using QBTemplate.Class;
using QBTemplate.Class.Services;
using QBTemplate.Views;

namespace QBTemplate.ViewModels
{
    // ダイアログの使い方を示すサンプルページ
    [DIUserControl<Page3>]
    public partial class Page3ViewModel : ViewModelBase
    {
        #region Fields

        // 直前に操作したダイアログの結果
        [ObservableProperty]
        private string result = string.Empty;

        #endregion

        #region ctor

        public Page3ViewModel(IDIContainer diContainer)
            : base(diContainer)
        {
        }

        #endregion

        #region Methods

        #region Command

        [RelayCommand]
        private async Task ShowInformationAsync()
        {
            await Dialog.ShowInformationAsync(Resources.Sample_MessageText);
            Result = Resources.Button_OK;
        }

        [RelayCommand]
        private async Task ShowAlertAsync()
        {
            await Dialog.ShowAlertAsync(Resources.Sample_MessageText);
            Result = Resources.Button_OK;
        }

        [RelayCommand]
        private async Task ShowErrorAsync()
        {
            await Dialog.ShowErrorAsync(Resources.Sample_MessageText);
            Result = Resources.Button_OK;
        }

        // OK / Cancel の選択結果を受け取る
        [RelayCommand]
        private async Task ShowWarningAsync()
        {
            var answer = await Dialog.ShowWarningAsync(Resources.Sample_MessageText);
            Result = answer == true ? Resources.Button_OK : Resources.Button_Cancel;
        }

        // Yes / No の選択結果を受け取る
        [RelayCommand]
        private async Task ShowConfirmAsync()
        {
            var answer = await Dialog.ShowConfirmAsync(Resources.Sample_MessageText);
            Result = answer == true ? Resources.Button_Yes : Resources.Button_No;
        }

        // キャンセルされた場合は結果を更新しない
        [RelayCommand]
        private async Task OpenFileAsync()
        {
            var path = await Dialog.ShowOpenFileDialog(Resources.Common_OpenFile);
            if (!string.IsNullOrEmpty(path))
            {
                Result = path;
            }
        }

        [RelayCommand]
        private async Task SaveFileAsync()
        {
            var path = await Dialog.ShowSaveFileDialog(Resources.Common_SaveFile);
            if (!string.IsNullOrEmpty(path))
            {
                Result = path;
            }
        }

        [RelayCommand]
        private async Task SelectFolderAsync()
        {
            var path = await Dialog.ShowSelectFolderDialog(Resources.Sample_SelectFolder);
            if (!string.IsNullOrEmpty(path))
            {
                Result = path;
            }
        }

        #endregion

        #endregion
    }
}
