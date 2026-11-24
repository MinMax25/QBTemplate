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
public partial class ShellViewModel : ViewModelBase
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
    private void ShowDocument()
    {
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string language = string.IsNullOrEmpty(_settingService.Language) ? "en-US" : _settingService.Language;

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
