using libQBAvalonia.Attributes;
using QBTemplate.Contracts.Services;
using QBTemplate.Views;

namespace QBTemplate.ViewModels;

[DIPage<Page5>]
public partial class Page5ViewModel : ViewModelBase
{
    public Page5ViewModel(IDIContainer diContainer)
        : base(diContainer)
    {
    }
}
