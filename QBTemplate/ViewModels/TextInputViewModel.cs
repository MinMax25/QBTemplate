using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using libQBAvalonia.Attributes;
using libQBAvalonia.Localization;
using QBTemplate.Contracts.ViewModels;
using QBTemplate.Views;

namespace QBTemplate.ViewModels;

[DIPage<TextInput>(CacheMode = PageCacheMode.Enabled)]
public partial class TextInputViewModel : ObservableValidator, INavigationAware, IDisposable
{
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessageResourceType = typeof(QBTemplate.Resources), ErrorMessageResourceName = nameof(QBTemplate.Resources.Sample_RequiredName))]
    private string name = string.Empty;

    [ObservableProperty]
    private string notes = string.Empty;

    [ObservableProperty]
    private decimal? quantity = 1;

    public TextInputViewModel()
    {
        ValidateAllProperties();
        LocalizationManager.Instance.PropertyChanged += OnLocalizationChanged;
    }

    public void OnNavigatedFrom()
    {
    }

    public void OnNavigatedTo(object parameter)
    {
    }

    private void OnLocalizationChanged(object sender, PropertyChangedEventArgs e)
    {
        ClearErrors();
        ValidateAllProperties();
    }

    public void Dispose()
    {
        LocalizationManager.Instance.PropertyChanged -= OnLocalizationChanged;
    }
}
