using libQBAvalonia.Attributes;

namespace QBTemplate.Services;

public sealed record PageRegistration(Type ViewModelType, Type ViewType, PageCacheMode CacheMode);
