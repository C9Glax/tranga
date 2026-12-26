namespace Common.Settings;

public static class Settings
{
    /// <summary>
    /// The value of the <c>AllowNSFW</c> environment variable when it is set to a valid boolean, otherwise <c>null</c>.
    /// </summary>
    private static bool? _allowNsfwFromEnv = bool.TryParse(Environment.GetEnvironmentVariable("AllowNSFW"), out bool envValue) ? envValue : null;
    private static bool _allowNsfw;

    /// <summary>
    /// Whether NSFW content is allowed. When the <c>AllowNSFW</c> environment variable is set it is final
    /// (see <see cref="AllowNSFWLocked"/>); otherwise the value can be changed at runtime.
    /// </summary>
    public static bool AllowNSFW
    {
        get => _allowNsfwFromEnv ?? _allowNsfw;
        set
        {
            if (AllowNSFWLocked)
                throw new InvalidOperationException("AllowNSFW is set through the AllowNSFW environment variable and cannot be changed at runtime.");
            UpdateValue(ref _allowNsfw, value);
        }
    }

    /// <summary>Whether <see cref="AllowNSFW"/> is fixed by the <c>AllowNSFW</c> environment variable.</summary>
    public static bool AllowNSFWLocked => _allowNsfwFromEnv.HasValue;

    /// <summary>The download language used while none is stored in the settings.</summary>
    public const string DefaultDownloadLanguage = "en";

    /// <summary>The shape of a language code accepted as download language, e.g. <c>en</c>, <c>pt-BR</c> or <c>es-419</c>.</summary>
    public const string DownloadLanguagePattern = "^[a-z]{2,3}(-([A-Z]{2}|[A-Z][a-z]{3}|[0-9]{3}))?$";

    /// <summary>
    /// The value of the <c>ChapterNamingScheme</c> environment variable when it is not empty, otherwise <c>null</c>.
    /// </summary>
    private static readonly string? _chapterNamingSchemeFromEnv = Environment.GetEnvironmentVariable("ChapterNamingScheme") is { Length: > 0 } envScheme ? envScheme : null;
    private static string _chapterNamingScheme = "?V(Vol. %V ) Ch. %C?T( - %T)";

    /// <summary>
    /// How chapter files are named. When the <c>ChapterNamingScheme</c> environment variable is set it is final
    /// (see <see cref="ChapterNamingSchemeLocked"/>); otherwise the value can be changed at runtime.
    /// </summary>
    public static string ChapterNamingScheme
    {
        get => _chapterNamingSchemeFromEnv ?? _chapterNamingScheme;
        set
        {
            if (ChapterNamingSchemeLocked)
                throw new InvalidOperationException("ChapterNamingScheme is set through the ChapterNamingScheme environment variable and cannot be changed at runtime.");
            UpdateValue(ref _chapterNamingScheme, value);
        }
    }

    /// <summary>Whether <see cref="ChapterNamingScheme"/> is fixed by the <c>ChapterNamingScheme</c> environment variable.</summary>
    public static bool ChapterNamingSchemeLocked => _chapterNamingSchemeFromEnv is not null;

    // ReSharper disable once RedundantAssignment
    private static void UpdateValue<T>(ref T val, T newValue)
    {
        val = newValue;
    }

    private static void ExportSettings()
    {
        // TODO
    }
    
}