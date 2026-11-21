using libQBAvalonia.Enums;
using libQBAvalonia.Settings;
using QBTemplate.Class.Enums;
using QBTemplate.Class.Services;
using Xunit;

namespace libQBAvalonia.Tests;

// 設定ストア(M-3)の、ファイルなし・内容不正・読み取り不能・バックアップ・保存失敗の分類を検証する。
// アクセス拒否やI/Oエラーは、OS権限に依存せず「ディレクトリがファイルの位置にある」「別ハンドルが排他的に開いている」
// という再現しやすい状態で作る
public class TomlSettingStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "QBSettingTests", Guid.NewGuid().ToString("N"));

    // 同じ秒に作られたバックアップ名の衝突を再現するため、時刻を固定する
    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private static readonly DateTimeOffset FixedNow = new(2026, 11, 21, 15, 30, 12, TimeSpan.Zero);

    private const string BackupStamp = "20261121-153012";

    public TomlSettingStoreTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private string SettingPath => Path.Combine(_directory, "Setting.toml");

    private TomlSettingStore<AppSettings> CreateStore(string? path = null)
        => new(path ?? SettingPath, new FixedTimeProvider(FixedNow));

    private string[] BackupFiles() => Directory.GetFiles(_directory, "*.bak");

    [Fact]
    public void Load_FileMissing_ReturnsDefaultsWithoutError()
    {
        var result = CreateStore().Load();

        Assert.Equal(SettingLoadStatus.FileNotFound, result.Status);
        Assert.Null(result.BackupPath);
        Assert.Equal("Steel", result.Settings.ThemeColor);
        Assert.Equal(Pages.Page1, result.Settings.StartUpPage);
        Assert.False(File.Exists(SettingPath));
    }

    [Fact]
    public void Load_ValidFile_ReturnsItsValues()
    {
        File.WriteAllText(SettingPath, "BaseTheme = \"Light\"\nThemeColor = \"Red\"\nLanguage = \"ja-JP\"\nStartUpPage = \"Page3\"\n");

        var result = CreateStore().Load();

        Assert.Equal(SettingLoadStatus.Loaded, result.Status);
        Assert.Equal(BaseTheme.Light, result.Settings.BaseTheme);
        Assert.Equal("Red", result.Settings.ThemeColor);
        Assert.Equal("ja-JP", result.Settings.Language);
        Assert.Equal(Pages.Page3, result.Settings.StartUpPage);
        Assert.Empty(BackupFiles());
    }

    [Fact]
    public void Load_ValidFileWithBom_IsAccepted()
    {
        File.WriteAllBytes(SettingPath, [0xEF, 0xBB, 0xBF, .. "ThemeColor = \"Blue\"\n"u8.ToArray()]);

        var result = CreateStore().Load();

        Assert.Equal(SettingLoadStatus.Loaded, result.Status);
        Assert.Equal("Blue", result.Settings.ThemeColor);
    }

    [Fact]
    public void SaveThenLoad_RestoresValues_AtAnyCallerSpecifiedPath()
    {
        // 存在しないディレクトリも作成して保存できる。保存先はライブラリ側で固定されない
        foreach (var path in new[] { SettingPath, Path.Combine(_directory, "nested", "deeper", "Portable.toml") })
        {
            var store = CreateStore(path);
            store.Save(new AppSettings
            {
                BaseTheme = BaseTheme.Light,
                ThemeColor = "Green",
                Language = "ja-JP",
                StartUpPage = Pages.Page4,
            });

            Assert.True(File.Exists(path));

            var loaded = CreateStore(path).Load();
            Assert.Equal(SettingLoadStatus.Loaded, loaded.Status);
            Assert.Equal(BaseTheme.Light, loaded.Settings.BaseTheme);
            Assert.Equal("Green", loaded.Settings.ThemeColor);
            Assert.Equal("ja-JP", loaded.Settings.Language);
            Assert.Equal(Pages.Page4, loaded.Settings.StartUpPage);
        }

        // 一時ファイルが残らない
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp", SearchOption.AllDirectories));
    }

    [Fact]
    public void Load_TomlSyntaxError_IsInvalidAndOriginalContentIsBackedUp()
    {
        var original = "BaseTheme = [unclosed\nThemeColor = \"Red\"\n"u8.ToArray();
        File.WriteAllBytes(SettingPath, original);

        var result = CreateStore().Load();

        Assert.Equal(SettingLoadStatus.Invalid, result.Status);
        Assert.False(string.IsNullOrEmpty(result.InvalidReason));

        // 既定値が返り、バックアップに原本のバイト列がそのまま残る
        Assert.Equal("Steel", result.Settings.ThemeColor);
        Assert.Equal($"{SettingPath}.{BackupStamp}.bak", result.BackupPath);
        Assert.Equal(original, File.ReadAllBytes(result.BackupPath!));
        Assert.Equal(original, File.ReadAllBytes(SettingPath));
    }

    [Theory]
    [InlineData("BaseTheme = \"Purple\"")]
    [InlineData("StartUpPage = \"Page99\"")]
    [InlineData("StartUpPage = \"1\"")]
    [InlineData("StartUpPage = 1")]
    [InlineData("Language = 5")]
    public void Load_UndefinedEnumOrWrongType_IsInvalid(string line)
    {
        File.WriteAllText(SettingPath, line + "\n");

        var result = CreateStore().Load();

        Assert.Equal(SettingLoadStatus.Invalid, result.Status);
        Assert.Single(BackupFiles());
    }

    [Fact]
    public void Load_InvalidUtf8_IsInvalid()
    {
        File.WriteAllBytes(SettingPath, [0xFF, 0xFE, 0xFD, 0x00, 0x80]);

        var result = CreateStore().Load();

        Assert.Equal(SettingLoadStatus.Invalid, result.Status);
        Assert.Single(BackupFiles());
    }

    // 設定内容とは無関係な不具合を再現する型。デシリアライズ時のインスタンス生成で例外になる
    public sealed class ExplodingSettings
    {
        public static bool Armed { get; set; }

        public ExplodingSettings()
        {
            if (Armed)
            {
                throw new InvalidOperationException("bug in the settings type");
            }
        }
    }

    [Fact]
    public void Load_UnexpectedException_IsNotClassifiedAsInvalidAndNothingIsBackedUp()
    {
        var original = "Value = 1\n";
        File.WriteAllText(SettingPath, original);
        var store = new TomlSettingStore<ExplodingSettings>(SettingPath, new FixedTimeProvider(FixedNow));

        ExplodingSettings.Armed = true;
        try
        {
            // 設定破損とは判断せず(Invalidを返さず)、バックアップも作らずに例外として伝える
            var ex = Assert.Throws<System.Reflection.TargetInvocationException>(() => store.Load());
            Assert.IsType<InvalidOperationException>(ex.InnerException);
        }
        finally
        {
            ExplodingSettings.Armed = false;
        }

        Assert.Equal(original, File.ReadAllText(SettingPath));
        Assert.Empty(BackupFiles());
    }

    [Fact]
    public void Backup_NeverOverwritesExistingBackups()
    {
        File.WriteAllText(SettingPath, "broken = [");

        // 先に、同名のバックアップが別の内容で存在する
        var occupied = $"{SettingPath}.{BackupStamp}.bak";
        File.WriteAllText(occupied, "existing backup");

        var first = CreateStore().Load();
        var second = CreateStore().Load();

        Assert.Equal("existing backup", File.ReadAllText(occupied));
        Assert.NotEqual(occupied, first.BackupPath);
        Assert.NotEqual(first.BackupPath, second.BackupPath);
        Assert.Equal("broken = [", File.ReadAllText(first.BackupPath!));
        Assert.Equal("broken = [", File.ReadAllText(second.BackupPath!));
        Assert.Equal(3, BackupFiles().Length);
    }

    [Fact]
    public void Backup_Failure_ThrowsAndLeavesTheOriginalUntouched()
    {
        File.WriteAllText(SettingPath, "broken = [");

        // バックアップ先の名前をディレクトリが占有していて、ファイルを作成できない
        Directory.CreateDirectory($"{SettingPath}.{BackupStamp}.bak");

        var ex = Assert.Throws<SettingBackupException>(() => CreateStore().Load());

        Assert.Equal(SettingPath, ex.FilePath);
        Assert.Equal("broken = [", File.ReadAllText(SettingPath));
        Assert.Empty(BackupFiles());
    }

    [Fact]
    public void Load_AccessDenied_IsReadErrorNotCorruption()
    {
        // ファイルの位置にディレクトリがあり、開こうとするとアクセス拒否になる
        Directory.CreateDirectory(SettingPath);

        var ex = Assert.Throws<SettingReadException>(() => CreateStore().Load());

        Assert.Equal(SettingPath, ex.FilePath);
        Assert.IsType<UnauthorizedAccessException>(ex.InnerException);
        Assert.True(Directory.Exists(SettingPath));
        Assert.Empty(BackupFiles());
    }

    [Fact]
    public void Load_IoError_IsReadErrorAndDoesNotTouchTheFile()
    {
        var original = "ThemeColor = \"Red\"\n";
        File.WriteAllText(SettingPath, original);

        // 別ハンドルが排他的に開いていて、共有違反(I/Oエラー)になる。内容は正常なので、破損扱いにしてはならない
        using (new FileStream(SettingPath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var ex = Assert.Throws<SettingReadException>(() => CreateStore().Load());

            Assert.IsAssignableFrom<IOException>(ex.InnerException);
        }

        Assert.Equal(original, File.ReadAllText(SettingPath));
        Assert.Empty(BackupFiles());
        Assert.Equal([SettingPath], Directory.GetFileSystemEntries(_directory));
    }

    [Fact]
    public void Save_Failure_ThrowsAndKeepsTheExistingFile()
    {
        var store = CreateStore();
        store.Save(new AppSettings { ThemeColor = "Red" });
        var before = File.ReadAllBytes(SettingPath);

        // 読み取りだけを許可して開かれていると、置き換えに失敗する
        using (new FileStream(SettingPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var ex = Assert.Throws<SettingSaveException>(() => store.Save(new AppSettings { ThemeColor = "Blue" }));

            Assert.Equal(SettingPath, ex.FilePath);
        }

        Assert.Equal(before, File.ReadAllBytes(SettingPath));
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    [Fact]
    public void Save_DirectoryCannotBeCreated_Throws()
    {
        // ディレクトリを作るべき位置に、同名のファイルがある
        var blocker = Path.Combine(_directory, "blocker");
        File.WriteAllText(blocker, "file");

        var store = CreateStore(Path.Combine(blocker, "Setting.toml"));

        Assert.Throws<SettingSaveException>(() => store.Save(new AppSettings()));
        Assert.Equal("file", File.ReadAllText(blocker));
    }
}
