namespace Extensions.Extensions.AppriseExtensions;

public sealed class Discord(string serviceUrl) : AppriseExtension(serviceUrl)
{
    public Discord(string webhookId, string webhookToken) : this(CreateServiceUrl(webhookId, webhookToken))
    {
    }

    public static string CreateServiceUrl(string webhookId, string webhookToken) =>
        $"discord://{webhookId}/{webhookToken}?botname=Tranga";
}
