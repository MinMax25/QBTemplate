using libQBAvalonia.Attributes;

namespace QBTemplate.Services
{
    // DIPage属性から収集した、ナビゲーション対象ページの登録情報
    public sealed record PageRegistration(Type ViewModelType, Type ViewType, PageCacheMode CacheMode);
}
