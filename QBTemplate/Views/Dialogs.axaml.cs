using Avalonia.Controls;
using QBTemplate.ViewModels;

namespace QBTemplate.Views;

public partial class Dialogs
    : UserControl
{
    public Dialogs()
    {
        InitializeComponent();
    }

    public Dialogs(DialogsViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }
}
