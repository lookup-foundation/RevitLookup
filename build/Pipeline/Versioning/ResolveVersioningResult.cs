namespace Build.Pipeline.Versioning;

/// <summary>
///     Represents the versions that the compile, package, and publish steps use.
/// </summary>
public sealed record ResolveVersioningResult
{
    /// <summary>
    ///     Gets or initializes the version of the release, equal to the name of its Git tag.
    /// </summary>
    /// <example><c>2027.0.4</c> or <c>2027.1.0-preview.1</c>.</example>
    public required string Version { get; init; }

    /// <summary>
    ///     Gets or initializes the tag of the previous release, or <see langword="null" /> if no earlier commit has a tag.
    /// </summary>
    /// <example><c>2027.0.3</c>.</example>
    public required string? PreviousVersion { get; init; }

    /// <summary>
    ///     Gets or initializes the version of the add-in for each supported version of Revit.
    /// </summary>
    public required IReadOnlyList<AddinVersion> Addins { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the version of the release has a prerelease label.
    /// </summary>
    public bool IsPrerelease => Version.Contains('-');
}
