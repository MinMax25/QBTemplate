using Avalonia.Controls;
using QBTemplate.ViewModels;

namespace QBTemplate.Views;

public partial class Collections
    : UserControl
{
    public Collections()
    {
        InitializeComponent();
    }

    public Collections(CollectionsViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }
}
