using Avalonia.Controls;
using QBTemplate.ViewModels;

namespace QBTemplate.Views
{
    public partial class SettingPage
        : UserControl
    {
        public SettingPage()
        {
            InitializeComponent();
        }

        public SettingPage(SettingViewModel viewModel)
            : this()
        {
            DataContext = viewModel;
        }
    }
}
