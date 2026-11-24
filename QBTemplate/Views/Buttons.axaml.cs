using Avalonia.Controls;
using QBTemplate.ViewModels;

namespace QBTemplate.Views;

public partial class Buttons
    : UserControl
{
    public Buttons()
    {
        InitializeComponent();
    }

    public Buttons(ButtonsViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }
}
