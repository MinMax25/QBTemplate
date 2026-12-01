using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libQBAvalonia.Attributes;
using libQBAvalonia.DialogServices;
using libQBAvalonia.Localization;
using libQBAvalonia.WindowServices;
using Material.Icons;
using QBTemplate.Contracts.Services;
using QBTemplate.Contracts.Views;
using QBTemplate.Services;
using QBTemplate.Views;

namespace QBTemplate.ViewModels;

[DIWindow<IShellWindow, ShellWindow>]
public partial class ShellViewModel : ViewModelBase, IWindowClosingAware
{
    #region Fields

    [ObservableProperty]
    private NavMenuItem _selectedMenuItem;

    [ObservableProperty]
    private NavMenuItem _selectedOptionItem;

    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    private bool _isPaneOpen;

    private bool _isSyncingSelection;

    private readonly INavigationService _navigation;
    private readonly IDialogService _dialog;
    private readonly IWindowService _windowService;
    private readonly ISettingService _settingService;

    #endregion

    #region Properties

    public string AboutCaption
    {
        get
        {
            var format = LocalizationManager.Instance.Require(() => QBTemplate.Resources.MenuHelpAboutCaption);
            return string.Format(format, AppName);
        }
    }

    private string AppName
    {
        get
        {
            return typeof(App).Assembly.GetName().Name;
        }
    }

    public ObservableCollection<NavMenuItem> MenuItems { get; } =
    [
        NavMenuItem.Create("QBTemplate.Resources.Title_TextInput", Resources.Title_TextInput, MaterialIconKind.FormTextbox, typeof(TextInputViewModel)),
        NavMenuItem.Create("QBTemplate.Resources.Title_Selection", Resources.Title_Selection, MaterialIconKind.CheckboxMarkedOutline, typeof(SelectionViewModel)),
        NavMenuItem.Create("QBTemplate.Resources.Title_Buttons", Resources.Title_Buttons, MaterialIconKind.GestureTapButton, typeof(ButtonsViewModel)),
        NavMenuItem.Create("QBTemplate.Resources.Title_Collections", Resources.Title_Collections, MaterialIconKind.Table, typeof(CollectionsViewModel)),
        NavMenuItem.Create("QBTemplate.Resources.Title_Layout", Resources.Title_Layout, MaterialIconKind.ViewGridOutline, typeof(LayoutViewModel)),
        NavMenuItem.Create("QBTemplate.Resources.Title_Dialogs", Resources.Title_Dialogs, MaterialIconKind.MessageOutline, typeof(DialogsViewModel)),
        NavMenuItem.Create("QBTemplate.Resources.Title_Progress", Resources.Title_Progress, MaterialIconKind.ProgressClock, typeof(ProgressViewModel))
    ];

    public ObservableCollection<NavMenuItem> OptionMenuItems { get; } =
    [
        NavMenuItem.Create("QBTemplate.Resources.Setting_PageTitle", Resources.Setting_PageTitle, MaterialIconKind.CogOutline, typeof(SettingViewModel))
    ];

    #endregion

    #region ctor

    public ShellViewModel(
        INavigationService navigation,
        IDialogService dialog,
        IWindowService windowService,
        ISettingService settingService)
    {
        _navigation = navigation;
        _dialog = dialog;
        _windowService = windowService;
        _settingService = settingService;

        Title = AppName;
        _navigation.Navigated += OnNavigated;
        LocalizationManager.Instance.PropertyChanged += OnLocalizationChanged;
    }

    #endregion

    #region Methods

    #region Window Closing

    // メインウィンドウを閉じる前に、設定の保存より先に呼ばれる。false を返すと終了を取り消す。
    // 派生アプリは、終了の確認、非同期の後処理、進捗表示をここに実装する
    public Task<bool> OnWindowClosingAsync()
    {
        return Task.FromResult(true);
    }

    #endregion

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

    [RelayCommand]
    private async Task ShowAboutAsync()
    {
        await _windowService.ShowWindowWithCallbackAsync<About, AboutViewModel, object>();
    }

    [RelayCommand]
    private async Task ShowDocumentAsync()
    {
        await OpenDocumentAsync(AppContext.BaseDirectory, LaunchFileAsync);
    }

    internal async Task OpenDocumentAsync(string baseDirectory, Func<string, Task<bool>> launcher)
    {
        var path = ResolveDocumentPath(baseDirectory, _settingService.Language);
        if (path == null)
        {
            Trace.TraceWarning($"Manual document not found under '{baseDirectory}'.");
            await NotifyOpenDocumentFailedAsync();
            return;
        }

        try
        {
            var launched = await launcher(path);
            if (!launched)
            {
                Trace.TraceWarning($"Launcher returned false for document '{path}'.");
                await NotifyOpenDocumentFailedAsync();
            }
        }
        catch (Exception ex)
        {
            Trace.TraceError($"Failed to open document '{path}': {ex}");
            await NotifyOpenDocumentFailedAsync();
        }
    }

    internal static string ResolveDocumentPath(string baseDirectory, string languageCode)
    {
        var language = SettingService.NormalizeLanguageCode(
            string.IsNullOrWhiteSpace(languageCode) ? SettingService.DefaultLanguage : languageCode);

        string path = language switch
        {
            var code when string.Equals(code, "ja-JP", StringComparison.OrdinalIgnoreCase)
                => Path.Combine(baseDirectory, "Resources", "Document", "Manual", "ja", "index.html"),
            var code when string.Equals(code, "en-US", StringComparison.OrdinalIgnoreCase)
                => Path.Combine(baseDirectory, "Resources", "Document", "Manual", "en", "index.html"),
            _ => ResolveExternalManualPath(baseDirectory, language)
        };

        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            path = Path.Combine(baseDirectory, "Resources", "Document", "Manual", "en", "index.html");
        }

        return File.Exists(path) ? path : null;
    }

    private static string ResolveExternalManualPath(string baseDirectory, string language)
    {
        var exact = Path.Combine(baseDirectory, "Languages", language, "Manual", "index.html");
        if (File.Exists(exact))
        {
            return exact;
        }

        var languagesRoot = Path.Combine(baseDirectory, "Languages");
        if (!Directory.Exists(languagesRoot))
        {
            return exact;
        }

        var matchedDirectory = Directory.EnumerateDirectories(languagesRoot)
            .FirstOrDefault(dir => string.Equals(Path.GetFileName(dir), language, StringComparison.OrdinalIgnoreCase));

        return matchedDirectory != null
            ? Path.Combine(matchedDirectory, "Manual", "index.html")
            : exact;
    }

    private static async Task<bool> LaunchFileAsync(string path)
    {
        var fullPath = Path.GetFullPath(path);
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: Window mainWindow }
            && TopLevel.GetTopLevel(mainWindow)?.Launcher is { } launcher)
        {
            return await launcher.LaunchUriAsync(new Uri(fullPath));
        }

        using var process = Process.Start(new ProcessStartInfo(fullPath)
        {
            UseShellExecute = true
        });
        return process != null;
    }

    private async Task NotifyOpenDocumentFailedAsync()
    {
        var message = LocalizationManager.Instance.Require(() => QBTemplate.Resources.Error_OpenDocumentFailed);
        await _dialog.ShowErrorAsync(message);
    }

    [RelayCommand]
    private void NewFile()
    {
    }

    [RelayCommand]
    private async Task OpenFileAsync()
    {
        var path = await _dialog.ShowOpenFileDialog(Resources.Common_OpenFile);

        if (path == null)
        {
            return;
        }
    }

    [RelayCommand]
    private async Task SaveFileAsync()
    {
        var path = await _dialog.ShowSaveFileDialog(Resources.Common_SaveFile);

        if (path == null)
        {
            return;
        }
    }

    [RelayCommand]
    private void Close()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
            && desktop.MainWindow is Window mainWindow)
        {
            _windowService.CloseWindow(mainWindow);
        }
    }

    #endregion

    #region EventHandler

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
    }

    #endregion

    #region General

    private void NavigateBySelection(NavMenuItem item)
    {
        if (_isSyncingSelection || item?.TargetPageType == null)
        {
            return;
        }

        _navigation.NavigateTo(item.TargetPageType.FullName);
    }

    #endregion

    #region Dispose

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _navigation.Navigated -= OnNavigated;
            LocalizationManager.Instance.PropertyChanged -= OnLocalizationChanged;
        }

        base.Dispose(disposing);
    }

    #endregion

    #endregion
}
