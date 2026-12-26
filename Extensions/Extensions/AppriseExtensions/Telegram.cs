namespace Extensions.Extensions.AppriseExtensions;

public sealed class Telegram(string serviceUrl) : AppriseExtension(serviceUrl)
{
    public Telegram(string token, string chatId) : this(CreateServiceUrl(token, chatId))
    {
    }
    
    
    public static string CreateServiceUrl(string token, string chatId) => $"tgram://{token}/{chatId}";
}