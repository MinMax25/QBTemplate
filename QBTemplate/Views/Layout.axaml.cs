using Avalonia.Controls;
using QBTemplate.ViewModels;

namespace QBTemplate.Views;

public partial class Layout
    : UserControl
{
    public Layout()
    {
        InitializeComponent();
    }

    public Layout(LayoutViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }
}
