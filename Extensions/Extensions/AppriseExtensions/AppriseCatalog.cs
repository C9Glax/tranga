using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Common.Settings;

namespace Extensions.Extensions.AppriseExtensions;

/// <summary>
/// The services the apprise-api instance (<c>APPRISE_URL</c>) can send to, with what is needed to build their URLs.
/// </summary>
public static partial class AppriseCatalog
{
    // The names in the response of apprise-api are snake_case.
    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    /// <exception cref="HttpRequestException">Apprise is unreachable or did not answer with a success status.</exception>
    /// <exception cref="JsonException">The answer is not what apprise-api sends, e.g. because <c>APPRISE_URL</c> is wrong.</exception>
    public static async Task<AppriseService[]> GetServices(CancellationToken ct, HttpClient? client = null)
    {
        Details details = await GetDetails(ct, client);

        return details.Schemas
            .Select(ToService)
            .OrderBy(service => service.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <summary>Version of the Apprise library inside the apprise-api instance; apprise-api does not report its own.</summary>
    /// <exception cref="HttpRequestException">Apprise is unreachable or did not answer with a success status.</exception>
    /// <exception cref="JsonException">The answer is not what apprise-api sends, e.g. because <c>APPRISE_URL</c> is wrong.</exception>
    public static async Task<string?> GetVersion(CancellationToken ct, HttpClient? client = null) => (await GetDetails(ct, client)).Version;

    private static async Task<Details> GetDetails(CancellationToken ct, HttpClient? client)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, $"{EnvVars.AppriseUrl.TrimEnd('/')}/details/");
        // Without this apprise-api answers with a web page.
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        using HttpResponseMessage response = await (client ?? AppriseExtension.DefaultClient).SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Details>(Options, ct)
               ?? throw new JsonException("apprise-api returned no service details.");
    }

    private static AppriseService ToService(Schema schema)
    {
        Dictionary<string, Token> tokens = schema.Details.Tokens;
        // Longest template first, so that the fields are in the order they appear in the URL.
        string[] keys = schema.Details.Templates
            .OrderByDescending(template => Placeholder().Count(template))
            .SelectMany(template => Placeholder().Matches(template).Select(match => match.Groups[1].Value))
            .Where(key => key != "schema")
            .Distinct()
            .ToArray();

        return new AppriseService(
            schema.ServiceName,
            schema.SetupUrl,
            // encrypted protocols first, the first one is preselected
            [..schema.SecureProtocols ?? [], ..schema.Protocols ?? []],
            schema.Details.Templates,
            keys.Select(key => ToField(key, tokens)).ToArray());
    }

    private static AppriseServiceField ToField(string key, Dictionary<string, Token> tokens)
    {
        Token token = tokens[key];
        // A list, e.g. "targets", may consist of several kinds of entries, each marked by its own prefix.
        string? hint = token.Group is null
            ? null
            : string.Join(", ", token.Group.Where(tokens.ContainsKey).Select(member => $"{tokens[member].Prefix}{tokens[member].Name}"));

        return new AppriseServiceField(
            key,
            token.Name,
            token.Private,
            token.Type.StartsWith("list:") ? token.Delim?.FirstOrDefault() ?? "/" : null,
            token.Type.StartsWith("choice:") ? token.Values : null,
            hint);
    }

    [GeneratedRegex(@"\{(\w+)\}")]
    private static partial Regex Placeholder();

    private sealed record Details(string? Version, Schema[] Schemas);

    private sealed record Schema(string ServiceName, string? SetupUrl, string[]? Protocols, string[]? SecureProtocols, SchemaDetails Details);

    private sealed record SchemaDetails(string[] Templates, Dictionary<string, Token> Tokens);

    private sealed record Token(string Name, string Type, bool Private, string[]? Values, string[]? Delim, string[]? Group, string? Prefix);
}

/// <summary>A service Apprise can send notifications to.</summary>
/// <param name="Name">Display name of the service.</param>
/// <param name="SetupUrl">Apprise's documentation on how to get the values of the fields.</param>
/// <param name="Schemas">URL schemes of the service, the one to preselect first.</param>
/// <param name="Templates">
/// Possible shapes of the service URL, with <c>{schema}</c> and one placeholder per field, e.g. <c>{schema}://{host}/{token}</c>.
/// </param>
/// <param name="Fields">All values the templates ask for.</param>
public sealed record AppriseService(string Name, string? SetupUrl, string[] Schemas, string[] Templates, AppriseServiceField[] Fields);

/// <summary>One value of a service URL.</summary>
/// <param name="Key">Name of the placeholder in the templates.</param>
/// <param name="Name">Display name of the field.</param>
/// <param name="Secret">Whether the value is a credential.</param>
/// <param name="ListDelimiter">Set if several values can be entered, they are joined with this.</param>
/// <param name="Choices">Set if only these values are possible.</param>
/// <param name="Hint">What can be entered into a list, including the prefix of each kind of entry.</param>
public sealed record AppriseServiceField(string Key, string Name, bool Secret, string? ListDelimiter, string[]? Choices, string? Hint);
