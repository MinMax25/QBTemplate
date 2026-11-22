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
        var path = await Dialog.ShowOpenFileDialog(Resources.Common_OpenFile);

        if (path == null)
        {
            return;
        }
    }

    [RelayCommand]
    private async Task SaveFileAsync()
    {
        var path = await Dialog.ShowSaveFileDialog(Resources.Common_SaveFile);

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
            WindowService.CloseWindow(mainWindow);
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
