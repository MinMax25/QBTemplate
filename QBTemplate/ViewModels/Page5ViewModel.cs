using libQBAvalonia.Attributes;
using QBTemplate.Class;
using QBTemplate.Class.Services;
using QBTemplate.Views;

namespace QBTemplate.ViewModels
{
    [DIUserControl<Page5>]
    public partial class Page5ViewModel : ViewModelBase
    {
        public Page5ViewModel(IDIContainer diContainer)
            : base(diContainer)
        {
        }
    }
}
