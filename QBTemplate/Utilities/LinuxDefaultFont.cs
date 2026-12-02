using System.Diagnostics;
using Avalonia.Media;
using SkiaSharp;

namespace QBTemplate.Utilities;

// Linuxの既定フォントを、実在するSFNT（OpenType/TrueType）のファミリへ明示する。
// 背景：Linuxでfontconfigの一致がSFNTでないフォント（Type 1等）に当たると、Avalonia 12.2.xは既定フォントを解決できず、
//       起動に失敗する場合がある（Avalonia #22972 / #22973、本リポジトリのG5-3 GUI-01）。
// 方針：候補から実在し利用できるものを選んで DefaultFamilyName に指定する。適切な候補がなければ何も指定せず、
//       Avaloniaの既定に委ねる（起動の成功は保証しない）。Windows・macOSでは何もしない。
internal static class LinuxDefaultFont
{
    // 候補は優先順。多くのLinuxディストリビューションに入っているSFNT（TrueType）のサンセリフで、アプリ側で差し替えてよい。
    // Noto Sans：Ubuntu等の既定（検証環境のUbuntu 24.04でTrueTypeを確認）／DejaVu Sans・Liberation Sans：広く標準で入る
    internal static readonly string[] Candidates = { "Noto Sans", "DejaVu Sans", "Liberation Sans" };

    // SFNTの cmap テーブル（文字から字形への対応表）のタグ。Avaloniaが字形タイプフェイスの作成に必要とする
    private const uint CmapTag = 0x636D6170;

    // Linuxでない場合、または候補を選べない場合は null（FontManagerOptions を設定しない）
    internal static FontManagerOptions CreateOptions(bool isLinux, Func<string> selectFamily)
    {
        if (!isLinux)
        {
            return null;
        }

        var family = selectFamily();
        if (family is null)
        {
            // 診断メッセージは英語（ASCII）にする。DOTNET_DebugWriteToStdErr の標準エラーでは日本語が出力されないため
            Trace.TraceWarning($"LinuxDefaultFont: none of the candidates ({string.Join(", ", Candidates)}) is usable; leaving the Avalonia default font.");
            return null;
        }

        Trace.TraceInformation($"LinuxDefaultFont: default font family set to '{family}'.");
        return new FontManagerOptions { DefaultFamilyName = family };
    }

    internal static string SelectInstalled() => Select(Candidates, IsUsable);

    // 優先順に調べ、利用できる最初の候補を返す。なければ null
    internal static string Select(IEnumerable<string> candidates, Func<string, bool> isUsable)
    {
        foreach (var candidate in candidates)
        {
            if (isUsable(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    // 候補名と実際の一致を区別する。システムが別のフォントで代替した場合（ファミリ名が一致しない）は利用できないと見なす。
    // SFNT かどうかは、テーブルを持ち cmap があることを必要条件として確認する（字形作成の成功までは保証しない）。
    internal static bool IsUsable(string familyName)
    {
        // SKFontManager.Default は共有のため破棄しない。一致したタイプフェイスは、この呼出しが所有するため破棄する
        using var typeface = SKFontManager.Default.MatchFamily(familyName);
        return typeface is not null
            && string.Equals(typeface.FamilyName, familyName, StringComparison.OrdinalIgnoreCase)
            && typeface.TableCount > 0
            && typeface.GetTableSize(CmapTag) > 0;
    }
}
