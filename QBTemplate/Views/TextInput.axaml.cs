using Avalonia.Controls;
using QBTemplate.ViewModels;

namespace QBTemplate.Views;

public partial class TextInput
    : UserControl
{
    public TextInput()
    {
        InitializeComponent();
    }

    public TextInput(TextInputViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }
}
