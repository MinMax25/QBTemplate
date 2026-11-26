using System.ComponentModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using libQBAvalonia.Attributes;
using libQBAvalonia.Localization;
using QBTemplate.Views;

namespace QBTemplate.ViewModels;

[DIPage<Selection>(CacheMode = PageCacheMode.Enabled)]
public partial class SelectionViewModel : ViewModelBase, IDisposable
{
    public sealed class SelectionOptionItem(string key, string resourceKey, string fallback) : ObservableObject
    {
        public string Key { get; } = key;

        public string Label => LocalizationManager.Instance[resourceKey] ?? fallback;

        internal void RefreshLabel() => OnPropertyChanged(nameof(Label));
    }

    public IReadOnlyList<SelectionOptionItem> Options { get; }

    [ObservableProperty]
    private string selectedOption = "tab1";

    [ObservableProperty]
    private bool isOptionEnabled;

    [ObservableProperty]
    private string optionDetail = string.Empty;

    [ObservableProperty]
    private bool isAscending = true;

    [ObservableProperty]
    private int volume = 64;

    [ObservableProperty]
    private Color selectedColor = Colors.CornflowerBlue;

    public SelectionViewModel()
    {
        Options =
        [
            new SelectionOptionItem("tab1", "QBTemplate.Resources.Sample_Tab1", "Tab 1"),
            new SelectionOptionItem("tab2", "QBTemplate.Resources.Sample_Tab2", "Tab 2")
        ];
        LocalizationManager.Instance.PropertyChanged += OnLocalizationChanged;
    }

    private void OnLocalizationChanged(object sender, PropertyChangedEventArgs e)
    {
        foreach (var option in Options)
        {
            option.RefreshLabel();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            LocalizationManager.Instance.PropertyChanged -= OnLocalizationChanged;
        }

        base.Dispose(disposing);
    }
}
