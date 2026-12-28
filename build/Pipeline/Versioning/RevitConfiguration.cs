using System.Globalization;

namespace Build.Pipeline.Versioning;

/// <summary>
///     Provides the version of Revit that a solution configuration compiles for.
/// </summary>
internal static class RevitConfiguration
{
    /// <summary>
    ///     The start of the name of each <c>Release</c> configuration that compiles for a version of Revit.
    /// </summary>
    public const string ReleasePrefix = "Release.R";

    /// <summary>
    ///     Gets the version of Revit from the name of a solution configuration.
    /// </summary>
    /// <param name="configuration">The name of the configuration.</param>
    /// <param name="revitVersion">When this method returns, contains the four-digit version of Revit if the name contains one.</param>
    /// <returns><see langword="true" /> if the name ends with a two-digit version of Revit; otherwise, <see langword="false" />.</returns>
    /// <example><c>Release.R27</c> returns <c>2027</c>.</example>
    public static bool TryGetRevitVersion(string configuration, out int revitVersion)
    {
        revitVersion = 0;
        if (!configuration.StartsWith(ReleasePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var number = configuration.AsSpan(ReleasePrefix.Length);
        if (number.Length != 2 || !int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var shortVersion))
        {
            return false;
        }

        revitVersion = 2000 + shortVersion;
        return true;
    }
}
