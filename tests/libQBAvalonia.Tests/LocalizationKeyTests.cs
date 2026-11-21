using System.ComponentModel;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using libQBAvalonia.Localization;
using Xunit;

namespace libQBAvalonia.Tests;

// ローカライズのキー解決を検証する。
// AXAMLが完全修飾キーを直接指定していること、同じ翻訳文言を持つ別キーが衝突しないこと、
// 動的言語切替が従来どおり機能することを確認する。
public class LocalizationKeyTests
{
    // {loc:Loc Key=...} / {loc:Loc ...} の全記述
    private static readonly Regex LocUsage = new(@"\{loc:Loc\b", RegexOptions.Compiled);

    // ネストした波括弧（x:Staticなど）を含まない、キー文字列の直接指定
    private static readonly Regex DirectKey = new(@"\{loc:Loc\s+(?:Key\s*=\s*)?([^{},]+?)\s*\}", RegexOptions.Compiled);

    private const string ResourceGroup = "QBTemplate.Resources";

    // テスト用: 異なるキーが同じ文言を持ち、言語ごとに別の訳を返すリソース
    private sealed class FakeResourceManager : ResourceManager
    {
        public override string? GetString(string name, CultureInfo? culture)
        {
            var isJapanese = culture?.Name.StartsWith("ja", StringComparison.OrdinalIgnoreCase) == true;
            return (name, isJapanese) switch
            {
                ("KeyA", false) => "Same",
                ("KeyB", false) => "Same",
                ("KeyA", true) => "エー",
                ("KeyB", true) => "ビー",
                _ => null,
            };
        }
    }

    private static string FindProjectDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "QBTemplate", "QBTemplate.csproj");
            if (File.Exists(candidate))
            {
                return Path.Combine(dir.FullName, "QBTemplate");
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("QBTemplateプロジェクトのフォルダが見つかりません。");
    }

    private static IEnumerable<string> EnumerateAxamlFiles()
    {
        var root = FindProjectDirectory();
        var separator = Path.DirectorySeparatorChar;

        return Directory.EnumerateFiles(root, "*.axaml", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{separator}obj{separator}") && !f.Contains($"{separator}bin{separator}"));
    }

    [Fact]
    public void Axaml_LocKeys_AreFullyQualifiedStringsAndExistInResources()
    {
        var checkedCount = 0;
        var problems = new List<string>();

        foreach (var file in EnumerateAxamlFiles())
        {
            var text = File.ReadAllText(file);
            var usageCount = LocUsage.Matches(text).Count;
            var direct = DirectKey.Matches(text);

            // x:Staticなど、キー文字列を直接指定していない記述を検出する
            if (usageCount != direct.Count)
            {
                problems.Add($"{Path.GetFileName(file)}: キー文字列を直接指定していない記述がある ({usageCount - direct.Count}件)");
            }

            foreach (Match match in direct)
            {
                var key = match.Groups[1].Value;
                checkedCount++;

                if (!key.StartsWith(ResourceGroup + ".", StringComparison.Ordinal))
                {
                    problems.Add($"{Path.GetFileName(file)}: 完全修飾キーではない '{key}'");
                    continue;
                }

                var name = key[(ResourceGroup.Length + 1)..];

                // 既定(Invariant)と日本語の両方に存在すること
                foreach (var culture in new[] { CultureInfo.InvariantCulture, new CultureInfo("ja-JP") })
                {
                    if (QBTemplate.Resources.ResourceManager.GetString(name, culture) == null)
                    {
                        problems.Add($"{Path.GetFileName(file)}: リソースに存在しないキー '{key}' ({(culture.Name == "" ? "Invariant" : culture.Name)})");
                    }
                }
            }
        }

        Assert.True(checkedCount > 0, "AXAMLからローカライズキーを1件も検出できませんでした。");
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void SameValueWithDifferentKeys_ResolveToTheirOwnKeys()
    {
        var manager = LocalizationManager.Instance;
        manager.RegisterResourceManager("Test.SameValue", new FakeResourceManager());

        try
        {
            // 英語では2つのキーの文言が同一。逆引きがあるとどちらかのキーへ衝突する。
            manager.SetCulture("en-US");
            Assert.Equal("Same", manager["Test.SameValue.KeyA"]);
            Assert.Equal("Same", manager["Test.SameValue.KeyB"]);

            // 日本語では別々の訳。同一文言だった英語のときにキーを取り違えていないことを確認する。
            manager.SetCulture("ja-JP");
            Assert.Equal("エー", manager["Test.SameValue.KeyA"]);
            Assert.Equal("ビー", manager["Test.SameValue.KeyB"]);
        }
        finally
        {
            manager.SetCulture("en-US");
        }
    }

    [Fact]
    public void LocalizedString_FollowsDynamicLanguageSwitch()
    {
        var manager = LocalizationManager.Instance;
        manager.RegisterResourceManager("Test.Dynamic", new FakeResourceManager());

        var a = LocalizedString.GetOrCreate("Test.Dynamic.KeyA", "fallbackA");
        var b = LocalizedString.GetOrCreate("Test.Dynamic.KeyB", "fallbackB");
        var changed = new List<string>();
        ((INotifyPropertyChanged)a).PropertyChanged += (_, e) => changed.Add(e.PropertyName ?? string.Empty);

        try
        {
            manager.SetCulture("en-US");
            Assert.Equal("Same", a.Value);
            Assert.Equal("Same", b.Value);

            changed.Clear();
            manager.SetCulture("ja-JP");

            // 切替の通知でValueが再評価され、キーごとの訳に切り替わる
            Assert.Contains(nameof(LocalizedString.Value), changed);
            Assert.Equal("エー", a.Value);
            Assert.Equal("ビー", b.Value);

            manager.SetCulture("en-US");
            Assert.Equal("Same", a.Value);
            Assert.Equal("Same", b.Value);
        }
        finally
        {
            manager.SetCulture("en-US");
        }
    }

    [Fact]
    public void Indexer_DoesNotResolveKeyFromTranslatedValue()
    {
        var manager = LocalizationManager.Instance;
        manager.RegisterResourceManager("Test.NoReverse", new FakeResourceManager());
        manager.SetCulture("en-US");

        // 翻訳済み文字列そのものを渡してもキーへ逆引きされない（キー指定のみ有効）
        Assert.Null(manager["Same"]);
    }

    [Fact]
    public void Require_StillResolvesAndThrowsForUnknownKey()
    {
        var manager = LocalizationManager.Instance;
        manager.RegisterResourceManager(ResourceGroup, QBTemplate.Resources.ResourceManager);
        manager.SetCulture("en-US");

        Assert.False(string.IsNullOrEmpty(manager.Require(() => QBTemplate.Resources.Title_Page1)));
        Assert.Throws<KeyNotFoundException>(() => manager.Require<QBTemplate.Resources>("NoSuchKey_ForTest"));
    }
}
