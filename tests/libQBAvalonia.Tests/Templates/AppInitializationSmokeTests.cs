using QBTemplate.ViewModels;
using Xunit;

namespace libQBAvalonia.Tests.Templates;

// 製品化後の初期化ダミー残存を検出するスモークテスト。
// - QBTemplate 自身（アセンブリ名が "QBTemplate"）では、テンプレート用のプレースホルダーが維持されていることを検証する。
// - 新規アプリへ複写・名称変更した後（アセンブリ名が "QBTemplate" 以外）では、
//   Resources/license.txt のプレースホルダー文言や "QBTemplate" 識別子が未置換のまま残っていると確実に FAIL する。
public sealed class AppInitializationSmokeTests
{
    private const string TemplateAssemblyName = "QBTemplate";
    private const string PlaceholderMarker = "placeholder license text";

    [Fact]
    public void LicenseAndApplicationMetadata_MatchExpectedInitializationState()
    {
        var licensePath = Path.Combine(AppContext.BaseDirectory, "Resources", "license.txt");
        Assert.True(File.Exists(licensePath), $"License file not found: {licensePath}");

        var licenseText = File.ReadAllText(licensePath);
        using var about = new AboutViewModel();

        Assert.False(string.IsNullOrWhiteSpace(about.ApplicationName));
        // 版表記の語はローカライズされるため、版番号が含まれることを確認する
        Assert.Contains(AboutViewModel.ResolveVersion(typeof(QBTemplate.App).Assembly), about.Version);
        Assert.Equal(licenseText, about.License);

        if (string.Equals(about.ApplicationName, TemplateAssemblyName, StringComparison.Ordinal))
        {
            // テンプレート自身の不変条件：プレースホルダーが保持されていること
            Assert.Contains(PlaceholderMarker, licenseText, StringComparison.OrdinalIgnoreCase);
            return;
        }

        // 製品アプリの不変条件：テンプレート由来のダミーや識別子が残っていないこと
        var violations = ValidateProductLicense(about.ApplicationName, licenseText);
        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void ValidateProductLicense_DetectsPlaceholderAndTemplateLeftovers()
    {
        var placeholderViolations = ValidateProductLicense(
            "MyProductApp",
            "This is placeholder license text. Replace it with the appropriate license information for your application.");
        Assert.NotEmpty(placeholderViolations);

        var templateNameViolations = ValidateProductLicense(
            "MyProductApp",
            "Copyright (c) 2026 QBTemplate");
        Assert.NotEmpty(templateNameViolations);

        var emptyViolations = ValidateProductLicense("MyProductApp", "   ");
        Assert.NotEmpty(emptyViolations);

        var validViolations = ValidateProductLicense(
            "MyProductApp",
            "MIT License\nCopyright (c) 2026 Example");
        Assert.Empty(validViolations);
    }

    internal static IReadOnlyList<string> ValidateProductLicense(string applicationName, string? licenseText)
    {
        var violations = new List<string>();

        if (string.Equals(applicationName, TemplateAssemblyName, StringComparison.OrdinalIgnoreCase))
        {
            violations.Add("ApplicationName is still 'QBTemplate'.");
        }

        if (string.IsNullOrWhiteSpace(licenseText))
        {
            violations.Add("Resources/license.txt is empty.");
            return violations;
        }

        if (licenseText.Contains(PlaceholderMarker, StringComparison.OrdinalIgnoreCase))
        {
            violations.Add("Resources/license.txt still contains the placeholder license text.");
        }

        if (licenseText.Contains(TemplateAssemblyName, StringComparison.OrdinalIgnoreCase))
        {
            violations.Add("Resources/license.txt still contains 'QBTemplate'.");
        }

        return violations;
    }
}
