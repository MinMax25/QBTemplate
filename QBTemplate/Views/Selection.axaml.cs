using Avalonia.Controls;
using QBTemplate.ViewModels;

namespace QBTemplate.Views;

public partial class Selection
    : UserControl
{
    public Selection()
    {
        InitializeComponent();
    }

    public Selection(SelectionViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }
}
