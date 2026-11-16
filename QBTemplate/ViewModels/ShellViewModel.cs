using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libQBAvalonia.Attributes;
using libQBAvalonia.Localization;
using Material.Icons;
using QBTemplate.Class;
using QBTemplate.Class.Services;
using QBTemplate.Contracts.Views;
using QBTemplate.Views;

namespace QBTemplate.ViewModels
{
    [DIWindow<IShellWindow, ShellWindow>]
    public partial class ShellViewModel : ViewModelBase
    {
        #region Fields

        // メニューで現在選択されている項目
        [ObservableProperty]
        private NavMenuItem _selectedMenuItem;

        // オプションメニュー(設定等)で現在選択されている項目
        [ObservableProperty]
        private NavMenuItem _selectedOptionItem;

        // ウィンドウのタイトル文字列
        [ObservableProperty]
        private string _title;

        // メニューペインを開いているか
        [ObservableProperty]
        private bool _isPaneOpen;

        // ナビゲーション結果の反映中に、選択変更が再度ナビゲーションを起こさないためのフラグ
        private bool _isSyncingSelection;

        #endregion

        #region Properties

        // アプリケーション情報（バージョン等）のキャプション
        public string AboutCaption
        {
            get
            {
                var format = LocalizationManager.Instance.Require(() => QBTemplate.Resources.MenuHelpAboutCaption);
                return string.Format(format, AppName);
            }
        }

        // アプリケーション名
        private string AppName
        {
            get
            {
                return typeof(App).Assembly.GetName().Name;
            }
        }

        // メインメニュー項目
        public ObservableCollection<NavMenuItem> MenuItems { get; } =
        [
            NavMenuItem.CreateSeparator(),
            NavMenuItem.Create("QBTemplate.Resources.Title_Page1", Resources.Title_Page1, MaterialIconKind.ViewDashboardOutline, typeof(Page1ViewModel)),
            NavMenuItem.CreateSeparator(),
            NavMenuItem.Create("QBTemplate.Resources.Title_Page2", Resources.Title_Page2, MaterialIconKind.PencilOutline, typeof(Page2ViewModel)),
            NavMenuItem.Create("QBTemplate.Resources.Title_Page3", Resources.Title_Page3, MaterialIconKind.BookOutline, typeof(Page3ViewModel)),
            NavMenuItem.CreateSeparator(),
            NavMenuItem.Create("QBTemplate.Resources.Title_Page4", Resources.Title_Page4, MaterialIconKind.Monitor, typeof(Page4ViewModel)),
            NavMenuItem.CreateSeparator(),
            NavMenuItem.Create("QBTemplate.Resources.Title_Page5", Resources.Title_Page5, MaterialIconKind.InformationOutline, typeof(Page5ViewModel)),
            NavMenuItem.CreateSeparator()
        ];

        // オプションメニュー項目（設定等）
        public ObservableCollection<NavMenuItem> OptionMenuItems { get; } =
        [
            NavMenuItem.Create("QBTemplate.Resources.Setting_PageTitle", Resources.Setting_PageTitle, MaterialIconKind.CogOutline, typeof(SettingViewModel))
        ];

        #endregion

        #region ctor

        public ShellViewModel(IDIContainer diContainer)
            : base(diContainer)
        {
            Title = AppName;
            Navigation.Navigated += OnNavigated;
            LocalizationManager.Instance.PropertyChanged += OnLocalizationChanged;
        }

        #endregion

        #region Methods

        #region Property Change Handler

        partial void OnSelectedMenuItemChanged(NavMenuItem value)
        {
            NavigateBySelection(value);
        }

        partial void OnSelectedOptionItemChanged(NavMenuItem value)
        {
            NavigateBySelection(value);
        }

        #endregion

        #region Command

        [RelayCommand]
        private void TogglePane()
        {
            IsPaneOpen = !IsPaneOpen;
        }

        [RelayCommand(CanExecute = nameof(CanGoBack))]
        private void GoBack()
        {
            Navigation.GoBack();
        }

        [RelayCommand]
        private async Task ShowAboutAsync()
        {
            await WindowService.ShowWindowWithCallbackAsync<About, AboutViewModel, object>();
        }

        [RelayCommand]
        private void ShowDocument()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string language = string.IsNullOrEmpty(SettingService.Language) ? "en-US" : SettingService.Language;

            // 組み込み言語(ja-JP/en-US)のドキュメントはResources配下、
            // それ以外(言語パック)のドキュメントはLanguages/{culture}/Manual配下に置く。
            string path = language switch
            {
                "ja-JP" => Path.Combine(baseDir, "Resources", "Document", "Manual", "ja", "index.html"),
                "en-US" => Path.Combine(baseDir, "Resources", "Document", "Manual", "en", "index.html"),
                _ => Path.Combine(baseDir, "Languages", language, "Manual", "index.html")
            };

            if (File.Exists(path) == false)
            {
                path = Path.Combine(baseDir, "Resources", "Document", "Manual", "en", "index.html");
            }

            if (File.Exists(path) == false)
            {
                return;
            }

            Process.Start(new ProcessStartInfo(path)
            {
                UseShellExecute = true
            });
        }

        [RelayCommand]
        private void NewFile()
        {
            // TODO: 新規ファイル作成処理を実装する
        }

        [RelayCommand]
        private async Task OpenFileAsync()
        {
            var path = await Dialog.ShowOpenFileDialog(Resources.Common_OpenFile);

            if (path == null)
            {
                return;
            }

            // TODO: 取得したファイルパスを使って読み込み処理を実装する
        }

        [RelayCommand]
        private async Task SaveFileAsync()
        {
            var path = await Dialog.ShowSaveFileDialog(Resources.Common_SaveFile);

            if (path == null)
            {
                return;
            }

            // TODO: 取得したファイルパスを使って保存処理を実装する
        }

        [RelayCommand]
        private void Close()
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
                && desktop.MainWindow is Window mainWindow)
            {
                WindowService.CloseWindow(mainWindow);
            }
        }

        #endregion

        #region EventHandler

        // 言語切替時にAboutCaption(都度評価するgetter)の再評価をUIへ促す
        private void OnLocalizationChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            OnPropertyChanged(nameof(AboutCaption));
        }

        private void OnNavigated(object sender, string viewModelName)
        {
            _isSyncingSelection = true;
            try
            {
                SelectedMenuItem = MenuItems.FirstOrDefault(i => viewModelName == i.TargetPageType?.FullName);
                SelectedOptionItem = OptionMenuItems.FirstOrDefault(i => viewModelName == i.TargetPageType?.FullName);
            }
            finally
            {
                _isSyncingSelection = false;
            }

            GoBackCommand.NotifyCanExecuteChanged();
        }

        #endregion

        #region General

        private bool CanGoBack()
        {
            return Navigation.CanGoBack;
        }

        private void NavigateBySelection(NavMenuItem item)
        {
            if (_isSyncingSelection || item?.TargetPageType == null)
            {
                return;
            }

            Navigation.NavigateTo(item.TargetPageType.FullName);
        }

        #endregion

        #region Dispose

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Navigation.Navigated -= OnNavigated;
                LocalizationManager.Instance.PropertyChanged -= OnLocalizationChanged;
            }

            base.Dispose(disposing);
        }

        #endregion

        #endregion
    }
}
