namespace Common.Tests.Settings;

// Settings holds static mutable state shared across the whole test process, so each test
// restores the value it changed to avoid leaking state into other tests. Classes that change Settings share a
// collection, so they do not run in parallel.
[Collection(nameof(Common.Settings.Settings))]
public class SettingsTests
{
    [Fact]
    public void AllowNSFWCanBeUpdatedAfterInitialization()
    {
        Assert.SkipWhen(Common.Settings.Settings.AllowNSFWLocked, "AllowNSFW is locked by the environment variable.");
        bool original = Common.Settings.Settings.AllowNSFW;
        try
        {
            Common.Settings.Settings.AllowNSFW = !original;
            Assert.Equal(!original, Common.Settings.Settings.AllowNSFW);

            Common.Settings.Settings.AllowNSFW = original;
            Assert.Equal(original, Common.Settings.Settings.AllowNSFW);
        }
        finally
        {
            Common.Settings.Settings.AllowNSFW = original;
        }
    }

    [Fact]
    public void AllowNSFWThrowsWhenLockedByEnvironmentVariable()
    {
        Assert.SkipUnless(Common.Settings.Settings.AllowNSFWLocked, "AllowNSFW is not set through the environment variable.");

        bool original = Common.Settings.Settings.AllowNSFW;
        Assert.Throws<InvalidOperationException>(() => Common.Settings.Settings.AllowNSFW = !original);
        Assert.Equal(original, Common.Settings.Settings.AllowNSFW);
    }

    [Theory]
    [InlineData("en", true)]
    [InlineData("pt-BR", true)]
    [InlineData("es-419", true)]
    [InlineData("zh-Hant", true)]
    [InlineData("english", false)]
    [InlineData("EN", false)]
    [InlineData("en_US", false)]
    public void DownloadLanguagePatternAcceptsLanguageCodes(string code, bool accepted) =>
        Assert.Equal(accepted, System.Text.RegularExpressions.Regex.IsMatch(code, Common.Settings.Settings.DownloadLanguagePattern));

    [Fact]
    public void ChapterNamingSchemeCanBeUpdatedAfterInitialization()
    {
        Assert.SkipWhen(Common.Settings.Settings.ChapterNamingSchemeLocked, "ChapterNamingScheme is locked by the environment variable.");
        string original = Common.Settings.Settings.ChapterNamingScheme;
        try
        {
            Common.Settings.Settings.ChapterNamingScheme = "%C - %T";
            Assert.Equal("%C - %T", Common.Settings.Settings.ChapterNamingScheme);
        }
        finally
        {
            Common.Settings.Settings.ChapterNamingScheme = original;
        }
    }

    [Fact]
    public void ChapterNamingSchemeThrowsWhenLockedByEnvironmentVariable()
    {
        Assert.SkipUnless(Common.Settings.Settings.ChapterNamingSchemeLocked, "ChapterNamingScheme is not set through the environment variable.");

        string original = Common.Settings.Settings.ChapterNamingScheme;
        Assert.Throws<InvalidOperationException>(() => Common.Settings.Settings.ChapterNamingScheme = "%C");
        Assert.Equal(original, Common.Settings.Settings.ChapterNamingScheme);
    }
}