using QBTemplate.Utilities;
using Xunit;

namespace libQBAvalonia.Tests;

public sealed class LinuxDefaultFontTests
{
    [Fact]
    public void Select_ReturnsTheFirstUsableCandidateInOrder()
    {
        var usable = new HashSet<string> { "B", "C" };

        Assert.Equal("B", LinuxDefaultFont.Select(["A", "B", "C"], usable.Contains));
    }

    [Fact]
    public void Select_WhenNoCandidateIsUsable_ReturnsNull()
    {
        Assert.Null(LinuxDefaultFont.Select(["A", "B"], _ => false));
    }

    [Fact]
    public void CreateOptions_NotLinux_BypassesSelectionAndReturnsNull()
    {
        var selectorCalls = 0;

        var options = LinuxDefaultFont.CreateOptions(isLinux: false, () => { selectorCalls++; return "Noto Sans"; });

        Assert.Null(options);
        Assert.Equal(0, selectorCalls);
    }

    [Fact]
    public void CreateOptions_Linux_SetsOnlyTheSelectedDefaultFamilyName()
    {
        var options = LinuxDefaultFont.CreateOptions(isLinux: true, () => "DejaVu Sans");

        Assert.NotNull(options);
        Assert.Equal("DejaVu Sans", options.DefaultFamilyName);
        Assert.Null(options.FontFallbacks);
        Assert.Null(options.FontFamilyMappings);
    }

    [Fact]
    public void CreateOptions_LinuxWithoutUsableCandidate_ReturnsNullToLeaveAvaloniaDefault()
    {
        Assert.Null(LinuxDefaultFont.CreateOptions(isLinux: true, () => null));
    }

    [Fact]
    public void IsUsable_FamilyThatDoesNotExist_ReturnsFalse()
    {
        // 実際のSkiaSharpで確認する。存在しない名前は、システムが代替フォントを返しても、ファミリ名の不一致で利用不可になる
        Assert.False(LinuxDefaultFont.IsUsable($"QBTemplateNoSuchFont_{Guid.NewGuid():N}"));
    }
}
