#nullable enable

using System.Globalization;
using System.IO;
using QBTemplate.Services;

namespace QBTemplate.Converters;

public static class FlagImageProvider
{
    private const string BuiltInFlagsDirectory = "Resources/Flags";

    private const string LanguagePackDirectory = "Languages";

    public static string? Resolve(string cultureName)
    {
        return Resolve(cultureName, AppContext.BaseDirectory);
    }

    internal static string? Resolve(string cultureName, string baseDirectory)
    {
        if (string.IsNullOrWhiteSpace(cultureName))
        {
            return null;
        }

        var normalizedCulture = SettingService.NormalizeLanguageCode(cultureName);

        try
        {
            var countryCode = new RegionInfo(normalizedCulture).TwoLetterISORegionName.ToLowerInvariant();

            var builtInPath = Path.Combine(
                baseDirectory,
                BuiltInFlagsDirectory,
                $"{countryCode}.png");
            if (File.Exists(builtInPath))
            {
                return builtInPath;
            }

            var languagePackDirectory = ResolveLanguagePackDirectory(baseDirectory, normalizedCulture);
            if (languagePackDirectory == null)
            {
                return null;
            }

            var languagePackPath = Path.Combine(languagePackDirectory, $"{countryCode}.png");
            if (File.Exists(languagePackPath))
            {
                return languagePackPath;
            }

            return Directory.EnumerateFiles(languagePackDirectory, "*.png", SearchOption.TopDirectoryOnly)
                .FirstOrDefault();
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static string? ResolveLanguagePackDirectory(string baseDirectory, string normalizedCulture)
    {
        var exact = Path.Combine(baseDirectory, LanguagePackDirectory, normalizedCulture);
        if (Directory.Exists(exact))
        {
            return exact;
        }

        var root = Path.Combine(baseDirectory, LanguagePackDirectory);
        if (!Directory.Exists(root))
        {
            return null;
        }

        return Directory.EnumerateDirectories(root)
            .FirstOrDefault(dir => string.Equals(Path.GetFileName(dir), normalizedCulture, StringComparison.OrdinalIgnoreCase));
    }
}
