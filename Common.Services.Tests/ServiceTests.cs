using Common.Tests;

namespace Common.Services.Tests;

public class ServiceTests : TrangaTest
{
    [Fact]
    public void ReadRabbitMqPassword_PasswordSet_WinsOverFile()
    {
        Assert.Equal("secret", Service.ReadRabbitMqPassword("secret", "/does/not/exist"));
    }

    [Fact]
    public async Task ReadRabbitMqPassword_OnlyFileSet_ReturnsTrimmedContent()
    {
        string file = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(file, "from-file\n", ct);

            Assert.Equal("from-file", Service.ReadRabbitMqPassword(null, file));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void ReadRabbitMqPassword_NothingSet_Throws()
    {
        Assert.Throws<Exception>(() => Service.ReadRabbitMqPassword(null, null));
    }
}
