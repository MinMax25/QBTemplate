using Avalonia.Controls;
using QBTemplate.ViewModels;

namespace QBTemplate.Views
{
    public partial class Page2
        : UserControl
    {
        public Page2()
        {
            InitializeComponent();
        }

        public Page2(Page2ViewModel viewModel)
            : this()
        {
            DataContext = viewModel;
        }
    }
}
