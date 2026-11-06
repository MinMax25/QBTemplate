using Avalonia.Controls;
using QBTemplate.ViewModels;

namespace QBTemplate.Views
{
    public partial class Page5
        : UserControl
    {
        public Page5()
        {
            InitializeComponent();
        }

        public Page5(Page5ViewModel viewModel)
            : this()
        {
            DataContext = viewModel;
        }
    }
}
