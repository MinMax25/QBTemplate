#nullable enable

using System.Globalization;
using System.IO;

namespace QBTemplate.Class.ValueConverters
{
    // カルチャコードと国旗画像の対応付けを担う。
    // 組み込み言語(en-US/ja-JP)の画像はResources/Flags/配下、
    // 外部言語パックの画像はLanguages/{culture}/配下に置く。
    // 画像はISO 3166-1 Alpha-2の小文字ファイル名(例: jp.png)で配置する。
    // 言語情報(LanguageInfo)には画像リソースを持たせず、対応付けはここに閉じる。
    public static class FlagImageProvider
    {
        private const string BuiltInFlagsDirectory = "Resources/Flags";

        private const string LanguagePackDirectory = "Languages";

        public static string? Resolve(string cultureName)
        {
            if (string.IsNullOrEmpty(cultureName))
            {
                return null;
            }

            try
            {
                var countryCode = new RegionInfo(cultureName).TwoLetterISORegionName.ToLowerInvariant();

                var builtInPath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    BuiltInFlagsDirectory,
                    $"{countryCode}.png");
                if (File.Exists(builtInPath))
                {
                    return builtInPath;
                }

                var languagePackDirectory = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    LanguagePackDirectory,
                    cultureName);
                var languagePackPath = Path.Combine(languagePackDirectory, $"{countryCode}.png");
                if (File.Exists(languagePackPath))
                {
                    return languagePackPath;
                }

                return Directory.Exists(languagePackDirectory)
                    ? Directory.EnumerateFiles(languagePackDirectory, "*.png", SearchOption.TopDirectoryOnly)
                        .FirstOrDefault()
                    : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
