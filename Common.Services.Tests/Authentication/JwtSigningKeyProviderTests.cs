using Common.Services.Authentication;
using Common.Tests;

namespace Common.Services.Tests.Authentication;

public class JwtSigningKeyProviderTests : TrangaTest
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetKey_NoSecret_Throws(string? configured)
    {
        Assert.Throws<Exception>(() => JwtSigningKeyProvider.GetKey(configured));
    }

    [Fact]
    public void GetKey_Secret_ReturnsThirtyTwoByteKey()
    {
        Assert.Equal(32, JwtSigningKeyProvider.GetKey("secret").Key.Length);
    }
}
