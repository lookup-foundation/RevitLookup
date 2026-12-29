using System.Text.Json.Serialization;
using Installer.Msi.Abstractions.Installation;

namespace Installer.Msi.Abstractions.Manifest;

/// <summary>
///     Represents the content and the identity of the installer packages for one version of Revit.
/// </summary>
/// <remarks>
///     The manifest contains the data of the release.
///     The installer project defines the user interface, the target platform, and the directory layout.
/// </remarks>
public sealed record InstallerManifest
{
    /// <summary>
    ///     The name of the product in the file names of the packages.
    /// </summary>
    public const string ProductName = "RevitLookup";

    /// <summary>
    ///     Gets or initializes the version of Revit that the packages install the add-in for.
    /// </summary>
    /// <value>The four-digit release year.</value>
    public required int RevitVersion { get; init; }

    /// <summary>
    ///     Gets or initializes the version of RevitLookup for this version of Revit.
    /// </summary>
    /// <example><c>2027.0.4</c> or <c>2027.1.0-preview.1</c>.</example>
    public required string Version { get; init; }

    /// <summary>
    ///     Gets or initializes the upgrade code that identifies all releases for this version of Revit.
    /// </summary>
    /// <remarks>If the installed product has the same upgrade code, the package replaces it.</remarks>
    public required Guid UpgradeCode { get; init; }

    /// <summary>
    ///     Gets or initializes the absolute path to the output directory of the packages.
    /// </summary>
    public required string OutputDirectory { get; init; }

    /// <summary>
    ///     Gets or initializes the absolute path to the published library of the custom actions.
    /// </summary>
    public required string CustomActionsLibrary { get; init; }

    /// <summary>
    ///     Gets or initializes the file sets that the packages install.
    /// </summary>
    /// <remarks>The file sets are installed in the order in which their roles first appear in the manifest.</remarks>
    public required IReadOnlyList<FileSet> Files { get; init; }

    /// <summary>
    ///     Gets the name of the product in the installer and in the list of the installed apps.
    /// </summary>
    /// <example><c>RevitLookup for Revit 2027</c>.</example>
    [JsonIgnore]
    public string DisplayName => $"{ProductName} for Revit {RevitVersion}";

    /// <summary>
    ///     Gets the file name of the package of the specified installation mode.
    /// </summary>
    /// <param name="mode">The installation mode.</param>
    /// <returns>The file name with the extension.</returns>
    /// <example>Version <c>2027.0.4</c> and <see cref="InstallationMode.SingleUser" /> return <c>RevitLookup-2027.0.4-SingleUser.msi</c>.</example>
    public string GetPackageFileName(InstallationMode mode)
    {
        return $"{ProductName}-{Version}-{mode}.msi";
    }

    /// <summary>
    ///     Represents a set of files selected from a source directory.
    /// </summary>
    public sealed record FileSet
    {
        /// <summary>
        ///     Gets or initializes the role of the file set, one of the <see cref="FileSetRoles" /> values.
        /// </summary>
        public required string Role { get; init; }

        /// <summary>
        ///     Gets or initializes the source directory of the glob patterns.
        /// </summary>
        /// <value>An absolute path, or a path relative to the directory of the manifest file.</value>
        public required string BasePath { get; init; }

        /// <summary>
        ///     Gets or initializes the glob patterns of the files to include.
        /// </summary>
        /// <remarks>The patterns follow the <see href="https://learn.microsoft.com/dotnet/core/extensions/file-globbing">.NET file globbing</see> format.</remarks>
        public required IReadOnlyList<string> Include { get; init; }

        /// <summary>
        ///     Gets or initializes the glob patterns of the files to exclude.
        /// </summary>
        /// <value>Defaults to an empty list.</value>
        /// <remarks>The patterns follow the <see href="https://learn.microsoft.com/dotnet/core/extensions/file-globbing">.NET file globbing</see> format.</remarks>
        public IReadOnlyList<string> Exclude { get; init; } = [];
    }
}
