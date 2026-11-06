using Avalonia.Controls;
using QBTemplate.ViewModels;

namespace QBTemplate.Views
{
    public partial class Page3
        : UserControl
    {
        public Page3()
        {
            InitializeComponent();
        }

        public Page3(Page3ViewModel viewModel)
            : this()
        {
            DataContext = viewModel;
        }
    }
}
