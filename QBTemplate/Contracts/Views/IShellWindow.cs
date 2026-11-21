using Avalonia.Controls;

namespace QBTemplate.Contracts.Views
{
    public interface IShellWindow
    {
        // キャッシュ有効(Enabled)のページを保持する表示領域。ページはVisual Treeに残したまま表示・非表示を切り替える
        Panel GetEnabledPageHost();

        // キャッシュ無効(Disabled)のページを表示する領域。ページはContentの差し替えで表示する
        ContentControl GetDisabledPageHost();

        void ShowWindow();

        void CloseWindow();
    }
}
