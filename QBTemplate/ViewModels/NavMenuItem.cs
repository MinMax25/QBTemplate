using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using libQBAvalonia.Localization;
using Material.Icons;

namespace QBTemplate.ViewModels;

public partial class NavMenuItem : ObservableObject
{
    private readonly string _localizationKey;

    private readonly string _fallback;

    public bool IsSeparator { get; }

    public bool IsItem => !IsSeparator;

    public MaterialIconKind Icon { get; }

    public Type TargetPageType { get; }

    public string Label => LocalizationManager.Instance[_localizationKey] ?? _fallback;

    private NavMenuItem(bool isSeparator, string localizationKey, string fallback, MaterialIconKind icon, Type targetPageType)
    {
        IsSeparator = isSeparator;
        _localizationKey = localizationKey;
        _fallback = fallback;
        Icon = icon;
        TargetPageType = targetPageType;

        if (!isSeparator)
        {
            LocalizationManager.Instance.PropertyChanged += OnLocalizationChanged;
        }
    }

    public static NavMenuItem CreateSeparator()
    {
        return new NavMenuItem(true, string.Empty, string.Empty, default, null);
    }

    public static NavMenuItem Create(string localizationKey, string fallback, MaterialIconKind icon, Type targetPageType)
    {
        return new NavMenuItem(false, localizationKey, fallback, icon, targetPageType);
    }

    private void OnLocalizationChanged(object sender, PropertyChangedEventArgs e)
    {
        OnPropertyChanged(nameof(Label));
    }
}
