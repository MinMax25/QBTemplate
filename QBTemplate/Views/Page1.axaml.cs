using Avalonia.Controls;
using QBTemplate.ViewModels;

namespace QBTemplate.Views
{
    public partial class Page1
        : UserControl
    {
        public Page1()
        {
            InitializeComponent();
        }

        public Page1(Page1ViewModel viewModel)
            : this()
        {
            DataContext = viewModel;
        }
    }
}
