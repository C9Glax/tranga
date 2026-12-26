// ReSharper disable InconsistentNaming

namespace Common.Settings;

public struct EnvVars
{
    public static readonly string DBName = Environment.GetEnvironmentVariable("DBName") ?? "tranga";
    public static readonly string? DBHost = Environment.GetEnvironmentVariable("DBHost");
    public static readonly string? DBUser = Environment.GetEnvironmentVariable("DBUser");
    public static readonly string? DBPass = Environment.GetEnvironmentVariable("DBPass");
    public static readonly string POSTGRES_HOST = Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "tranga-pg";
    public static readonly string POSTGRES_USER = Environment.GetEnvironmentVariable("POSTGRES_USER") ?? "postgres";
    public static readonly string POSTGRES_PASSWORD = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD") ?? "postgres";
    public static readonly int POSTGRES_PORT = Environment.GetEnvironmentVariable("POSTGRES_PORT") is { } var ? int.Parse(var) : 5432;
    public static readonly int DBConnectionLifetime = Environment.GetEnvironmentVariable("DBConnectionLifetime") is { } var ? int.Parse(var) : 60;
    public static readonly int DBConnectionTimeout = Environment.GetEnvironmentVariable("DBConnectionTimeout") is { } var ? int.Parse(var) : 30;
    public static readonly int DBCommandTimeout = Environment.GetEnvironmentVariable("DBCommandTimeout") is { } var ? int.Parse(var) : 60;
    public static readonly string SettingsFile = Environment.GetEnvironmentVariable("SETTINGS_FILE") ?? "settings.json";
    public static readonly int WorkersMin = Math.Max(Environment.GetEnvironmentVariable("WORKERS_MIN") is { } workersMin ? int.Parse(workersMin) : 1, 1);
    public static readonly int WorkersMax = Math.Max(Environment.GetEnvironmentVariable("WORKERS_MAX") is { } workersMax ? int.Parse(workersMax) : Math.Max(Environment.ProcessorCount / 2, 1), WorkersMin);
    public static readonly string? FlareSolverrUrl = string.IsNullOrEmpty(Environment.GetEnvironmentVariable("FLARESOLVERR_URL")) ? null : Environment.GetEnvironmentVariable("FLARESOLVERR_URL");
    public static readonly string AppriseUrl = Environment.GetEnvironmentVariable("APPRISE_URL") is { Length: > 0 } appriseUrl ? appriseUrl : "http://apprise:8000";
    public static readonly bool AllowPrivateSourceHosts = Environment.GetEnvironmentVariable("ALLOW_PRIVATE_SOURCE_HOSTS") is { } allowPrivate && bool.TryParse(allowPrivate, out bool allowed) && allowed;
    public static readonly string? MAL_CLIENT_ID = string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MAL_CLIENT_ID")) ? null : Environment.GetEnvironmentVariable("MAL_CLIENT_ID");
    public static readonly bool UseAuth = ParseUseAuth(Environment.GetEnvironmentVariable("UseAuth"));
    public static readonly string? AuthSigningKey = Environment.GetEnvironmentVariable("AUTH_SIGNING_KEY");

    /// <summary>
    /// <see langword="false"/> when unset or empty, as the shipped .env leaves it. Anything else has to be <c>true</c> or
    /// <c>false</c>: a typo must not silently turn authentication off.
    /// </summary>
    public static bool ParseUseAuth(string? value) => !string.IsNullOrEmpty(value) && bool.Parse(value);
}