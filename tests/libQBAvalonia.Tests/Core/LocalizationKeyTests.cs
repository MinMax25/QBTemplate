using System.ComponentModel;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using libQBAvalonia.Localization;
using Xunit;

namespace libQBAvalonia.Tests;

public class LocalizationKeyTests
{
    private static readonly Regex LocUsage = new(@"\{loc:Loc\b", RegexOptions.Compiled);

    private static readonly Regex DirectKey = new(@"\{loc:Loc\s+(?:Key\s*=\s*)?([^{},]+?)\s*\}", RegexOptions.Compiled);

    private const string ResourceGroup = "QBTemplate.Resources";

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
            manager.SetCulture("en-US");
            Assert.Equal("Same", manager["Test.SameValue.KeyA"]);
            Assert.Equal("Same", manager["Test.SameValue.KeyB"]);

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
    public void LocalizationManager_FollowsDynamicLanguageSwitchAndRaisesPropertyChanged()
    {
        var manager = LocalizationManager.Instance;
        manager.RegisterResourceManager("Test.Dynamic", new FakeResourceManager());

        var changed = new List<string>();
        PropertyChangedEventHandler handler = (_, e) => changed.Add(e.PropertyName ?? string.Empty);
        manager.PropertyChanged += handler;

        try
        {
            manager.SetCulture("en-US");
            Assert.Equal("Same", manager["Test.Dynamic.KeyA"]);
            Assert.Equal("Same", manager["Test.Dynamic.KeyB"]);

            changed.Clear();
            manager.SetCulture("ja-JP");

            Assert.NotEmpty(changed);
            Assert.Equal("エー", manager["Test.Dynamic.KeyA"]);
            Assert.Equal("ビー", manager["Test.Dynamic.KeyB"]);

            manager.SetCulture("en-US");
            Assert.Equal("Same", manager["Test.Dynamic.KeyA"]);
            Assert.Equal("Same", manager["Test.Dynamic.KeyB"]);
        }
        finally
        {
            manager.PropertyChanged -= handler;
            manager.SetCulture("en-US");
        }
    }

    [Fact]
    public void Indexer_DoesNotResolveKeyFromTranslatedValue()
    {
        var manager = LocalizationManager.Instance;
        manager.RegisterResourceManager("Test.NoReverse", new FakeResourceManager());
        manager.SetCulture("en-US");

        Assert.Null(manager["Same"]);
    }

    [Fact]
    public void Require_StillResolvesAndThrowsForUnknownKey()
    {
        var manager = LocalizationManager.Instance;
        manager.RegisterResourceManager(ResourceGroup, QBTemplate.Resources.ResourceManager);
        manager.SetCulture("en-US");

        Assert.False(string.IsNullOrEmpty(manager.Require(() => QBTemplate.Resources.Setting_PageTitle)));
        Assert.Throws<KeyNotFoundException>(() => manager.Require<QBTemplate.Resources>("NoSuchKey_ForTest"));
    }
}
