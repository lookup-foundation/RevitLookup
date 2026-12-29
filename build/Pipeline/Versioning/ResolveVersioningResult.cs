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

    /// <summary>
    ///     Gets the version of the NuGet package for one version of Revit.
    /// </summary>
    /// <param name="addin">The version of the add-in for the version of Revit.</param>
    /// <returns>The version of the add-in with the prerelease label of the release.</returns>
    /// <remarks>
    ///     <para>If the version of the add-in has its own label, the package has the version of the add-in.</para>
    ///     <para>A feed accepts each version once. Only a stable release therefore creates a stable package.</para>
    /// </remarks>
    /// <example>The release <c>2027.1.0-preview.1</c> with the add-in <c>2026.1.4</c> has the package <c>2026.1.4-preview.1</c>.</example>
    public string GetPackageVersion(AddinVersion addin)
    {
        return IsPrerelease && !addin.Version.Contains('-') ? $"{addin.Version}{Version[Version.IndexOf('-')..]}" : addin.Version;
    }
}
