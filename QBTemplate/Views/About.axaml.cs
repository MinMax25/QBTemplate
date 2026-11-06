using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;

namespace QBTemplate.Views
{
    public partial class About
        : Window
    {
        public About()
        {
            InitializeComponent();
        }

        private void OnLinkPressed(object sender, PointerPressedEventArgs e)
        {
            if (sender is Control { Tag: string url })
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                e.Handled = true;
            }
        }
    }
}
