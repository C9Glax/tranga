namespace Common.Services;

/// <summary>The version a third-party server of this installation reports about itself.</summary>
/// <param name="Name">Name of the software, e.g. <c>PostgreSQL</c>.</param>
/// <param name="Version">The reported version, <c>null</c> if the server could not be asked.</param>
public sealed record DependencyVersion(string Name, string? Version);
