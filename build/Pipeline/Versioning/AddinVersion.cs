namespace Build.Pipeline.Versioning;

/// <summary>
///     Represents the version of RevitLookup for one version of Revit.
/// </summary>
public sealed record AddinVersion
{
    /// <summary>
    ///     Gets or initializes the name of the solution configuration that compiles the add-in.
    /// </summary>
    /// <example><c>Release.R27</c>.</example>
    public required string Configuration { get; init; }

    /// <summary>
    ///     Gets or initializes the version of Revit.
    /// </summary>
    /// <example><c>2027</c>.</example>
    public required int RevitVersion { get; init; }

    /// <summary>
    ///     Gets or initializes the version of RevitLookup.
    /// </summary>
    /// <example><c>2027.0.4</c>.</example>
    public required string Version { get; init; }

    /// <summary>
    ///     Creates the version of the add-in for each solution configuration.
    /// </summary>
    /// <param name="configurations">The names of the solution configurations of the supported versions of Revit.</param>
    /// <param name="versions">The versions of RevitLookup keyed by the name of the configuration.</param>
    /// <returns>The versions in the order of <paramref name="configurations" />.</returns>
    /// <exception cref="InvalidOperationException">The names of the configurations and the keys of the versions differ, or a name contains no version of Revit.</exception>
    public static AddinVersion[] CreateAll(IReadOnlyCollection<string> configurations, IReadOnlyDictionary<string, string> versions)
    {
        var differences = configurations
            .Except(versions.Keys)
            .Select(configuration => $"The solution has the configuration '{configuration}' without a version.")
            .Concat(versions.Keys
                .Except(configurations)
                .Select(configuration => $"The version of '{configuration}' has no configuration in the solution."))
            .ToArray();

        if (differences.Length > 0)
        {
            throw new InvalidOperationException($"Cannot resolve the versions of the add-in. {string.Join(' ', differences)} Correct 'Build:Versions' in build/appsettings.json or the configurations of RevitLookup.slnx.");
        }

        return
        [
            .. configurations.Select(configuration => RevitConfiguration.TryGetRevitVersion(configuration, out var revitVersion)
                ? new AddinVersion
                {
                    Configuration = configuration,
                    RevitVersion = revitVersion,
                    Version = versions[configuration]
                }
                : throw new InvalidOperationException($"Cannot resolve the versions of the add-in. The name of the configuration '{configuration}' contains no version of Revit. Use a name in the form 'Release.R27'."))
        ];
    }
}
