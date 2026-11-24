using Avalonia.Controls;
using QBTemplate.ViewModels;

namespace QBTemplate.Views;

public partial class Progress
    : UserControl
{
    public Progress()
    {
        InitializeComponent();
    }

    public Progress(ProgressViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }
}
