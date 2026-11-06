#nullable enable

using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;

namespace QBTemplate.Class.ValueConverters
{
    // カルチャコード(例: "ja-JP")を、対応する国旗画像に変換する。
    // 画像パスの解決自体はFlagImageProviderの責務。
    public class FlagConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not string cultureName)
            {
                return null;
            }

            if (FlagImageProvider.Resolve(cultureName) is not string path)
            {
                return null;
            }

            return new Bitmap(path);
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
