namespace Extensions.Extensions.AppriseExtensions;

public sealed class NtfySh(string serviceUrl) : AppriseExtension(serviceUrl)
{
   
    public NtfySh(bool https, string host, int port, string topic, string? user = null, string? password = null) : this(CreateServiceUrl(https, host, port, topic, user, password))
    {
    }

    public static string CreateServiceUrl(bool https, string host, int port, string topic, string? user = null,
        string? password = null) =>
        user is not null && password is not null
            ? $"ntfy{(https ? "s" : string.Empty)}://{Uri.EscapeDataString(user)}:{Uri.EscapeDataString(password)}@{host}:{port}/{topic}"
            : $"ntfy{(https ? "s" : string.Empty)}://{host}:{port}/{topic}";
}