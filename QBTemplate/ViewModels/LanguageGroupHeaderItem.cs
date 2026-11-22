#nullable enable

using System.ComponentModel;
using libQBAvalonia.Localization;

namespace QBTemplate.ViewModels;

public sealed class LanguageGroupHeaderItem : INotifyPropertyChanged
{
    public static readonly LanguageGroupHeaderItem BuiltIn = new("QBTemplate.Resources.BuiltInLanguages");

    public static readonly LanguageGroupHeaderItem LanguagePacks = new("QBTemplate.Resources.LanguagePacks");

    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly string _key;

    private LanguageGroupHeaderItem(string key)
    {
        _key = key;

        LocalizationManager.Instance.PropertyChanged += (sender, e) =>
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DisplayName)));
        };
    }

    public string Code => string.Empty;

    public bool IsSelectable => false;

    public string DisplayName
    {
        get
        {
            return LocalizationManager.Instance[_key] ?? _key;
        }
    }
}
