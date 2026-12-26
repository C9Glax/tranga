using Common.Settings;

namespace Common.Tests.Settings;

// EnvVars fields are `static readonly`, read from the environment once at type-initialization
// time for the whole test process, so these tests can only assert the values baked in at that
// point (i.e. the defaults, assuming the test environment doesn't set these variables) rather
// than exercising the "overridden by environment variable" branch in-process.
public class EnvVarsTests
{
    [Fact]
    public void WorkersMinDefaultsToOne()
    {
        Assert.Equal(1, EnvVars.WorkersMin);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("false", false)]
    [InlineData("true", true)]
    [InlineData("True", true)]
    public void ParseUseAuth_UnsetEmptyOrBoolean_ReturnsValue(string? value, bool expected)
    {
        Assert.Equal(expected, EnvVars.ParseUseAuth(value));
    }

    [Fact]
    public void ParseUseAuth_Typo_Throws()
    {
        Assert.Throws<FormatException>(() => EnvVars.ParseUseAuth("ture"));
    }
}