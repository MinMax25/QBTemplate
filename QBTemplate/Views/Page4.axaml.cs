using Avalonia.Controls;
using QBTemplate.ViewModels;

namespace QBTemplate.Views
{
    public partial class Page4
        : UserControl
    {
        public Page4()
        {
            InitializeComponent();
        }

        public Page4(Page4ViewModel viewModel)
            : this()
        {
            DataContext = viewModel;
        }
    }
}
