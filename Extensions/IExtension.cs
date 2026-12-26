namespace Extensions;

/// <summary>
/// An interface to an external service that provides metadata, downloads manga, or both. Searching manga uses the
/// metadata providers, as download sites are often inaccurate or out of date.
/// <para>
/// To add one: generate a client with GeneratedExtensionClients if the service has an OpenAPI definition; implement
/// <see cref="IDownloadExtension"/> and/or <see cref="IMetadataExtension"/> with a unique <see cref="Identifier"/> (see
/// Extensions/MangaDex.cs for both, Extensions/MangaUpdates.cs for metadata only); register it in
/// <see cref="BuiltInDownloadExtensionProvider"/> and/or <see cref="MetadataExtensionsCollection"/>; test it in
/// Extensions.Tests/Extensions, extending DownloadExtensionTests or ExtensionTests.
/// </para>
/// </summary>
public interface IExtension
{
    /// <summary>
    /// The unique Extension Identifier
    /// </summary>
    public Guid Identifier { get; init; }
    
    /// <summary>
    /// The name of the Extension
    /// </summary>
    public string Name { get; init; }
    
    /// <summary>
    /// The Url of the extension
    /// </summary>
    public string BaseUrl { get; init; }

    /// <summary>
    /// Url to the extension's icon/logo, shown by the frontend. Absolute for the built-in extensions; providers of
    /// dynamic extensions may use a gateway-relative path.
    /// </summary>
    public string IconUrl { get; init; }
}