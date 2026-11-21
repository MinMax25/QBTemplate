using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libQBAvalonia.Attributes;
using QBTemplate.Class;
using QBTemplate.Class.Enums;
using QBTemplate.Class.Services;
using QBTemplate.Views;

namespace QBTemplate.ViewModels
{
    // 入力コントロールの使い方を示すサンプルページ
    [DIPage<Page1>(CacheMode = PageCacheMode.Enabled)]
    public partial class Page1ViewModel : ViewModelBase
    {
        #region Fields

        // TextBox: 通常入力
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ClearCommand))]
        private string name = string.Empty;

        // TextBox: ボタン付き入力(ファイル選択)
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ClearCommand))]
        private string filePath = string.Empty;

        // ComboBox: 列挙型から候補を生成
        [ObservableProperty]
        private Pages selectedPage = Pages.Page1;

        // CheckBox: 他のコントロールの有効状態を切り替える
        [ObservableProperty]
        private bool isOptionEnabled;

        // CheckBoxがオンの場合だけ入力できるTextBox
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ClearCommand))]
        private string optionDetail = string.Empty;

        // RadioButton: 2択をboolで表現する
        [ObservableProperty]
        private bool isAscending = true;

        // Slider: 値の範囲を持つ入力
        [ObservableProperty]
        private int volume = 64;

        #endregion

        #region Properties

        // ComboBoxの候補(列挙型の全値)
        public IReadOnlyList<Pages> PageChoices { get; } = Enum.GetValues<Pages>();

        #endregion

        #region ctor

        public Page1ViewModel(IDIContainer diContainer)
            : base(diContainer)
        {
        }

        #endregion

        #region Methods

        #region Command

        // ファイル選択ダイアログを開き、選択されたパスを反映する
        [RelayCommand]
        private async Task SelectFileAsync()
        {
            var selected = await Dialog.ShowOpenFileDialog(Resources.Common_OpenFile, path: FilePath);
            if (string.IsNullOrEmpty(selected))
            {
                return;
            }

            FilePath = selected;
        }

        // 入力内容を消去する。入力がない場合は実行できない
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
}
