namespace Extensions.Extensions.AppriseExtensions;

public sealed class Gotify(string serviceUrl) : AppriseExtension(serviceUrl)
{
    public Gotify(bool https, string host, int port, string apptoken) : this(CreateServiceUrl(https, host, port, apptoken))
    {
    }

    public static string CreateServiceUrl(bool https, string host, int port, string apptoken) =>
        $"gotify{(https ? "s" : string.Empty)}://{host}:{port}/{apptoken}";
}