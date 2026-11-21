using Avalonia.Controls;
using libQBAvalonia.Attributes;

namespace QBTemplate.Contracts.Services
{
    // ページの生成・キャッシュ・破棄を担当する。
    // 生成したページ(View/ViewModel)の所有者はこのサービスであり、呼び出し側は破棄しない。
    public interface IPageService
    {
        Type GetPageType(string key);

        // ページのキャッシュ方式(DIPage属性のCacheMode)を返す。未登録のキーは例外
        PageCacheMode GetCacheMode(string key);

        // ページを取得する。
        // キャッシュ有効のページは初回のみ生成して以降は同じインスタンスを返し、
        // 無効のページは呼び出しのたびに新規生成する。生成に失敗した場合は何も保持しない。
        Control GetPage(string key);

        // ページを手放す。キャッシュ無効のページは破棄し、キャッシュ有効のページは何もしない。
        void Release(Control page);
    }
}
