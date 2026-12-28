using System.Diagnostics.CodeAnalysis;

namespace Installer.Msi.Abstractions.WindowsInstaller;

/// <summary>
///     Provides the conversion of a version of RevitLookup to the product version that Windows Installer compares on an upgrade.
/// </summary>
/// <remarks>
///     The major number of a <see href="https://learn.microsoft.com/windows/win32/msi/productversion">product version</see> is at most 255, and the major number of RevitLookup is the version of Revit.
///     The conversion ignores the prerelease label, therefore a prerelease and its release have the same product version.
/// </remarks>
public static class MsiVersion
{
    /// <summary>
    ///     Converts a version of RevitLookup to the product version.
    /// </summary>
    /// <param name="version">The version of RevitLookup.</param>
    /// <param name="productVersion">When this method returns, contains the product version if <paramref name="version" /> has a major, minor, and patch number.</param>
    /// <returns><see langword="true" /> if the version was converted; otherwise, <see langword="false" />.</returns>
    /// <example>Both <c>2027.0.4</c> and <c>2027.0.4-preview.1</c> return <c>27.0.4</c>.</example>
    public static bool TryParse(string version, [NotNullWhen(true)] out Version? productVersion)
    {
        productVersion = null;
        if (!Version.TryParse(version.Split('-')[0], out var releaseVersion) || releaseVersion is not { Build: >= 0, Revision: < 0 })
        {
            return false;
        }

        productVersion = new Version(releaseVersion.Major % 100, releaseVersion.Minor, releaseVersion.Build);
        return true;
    }

    /// <summary>
    ///     Converts a version of RevitLookup to the product version.
    /// </summary>
    /// <param name="version">The version of RevitLookup.</param>
    /// <returns>The version whose major number is the last two digits of the version of Revit.</returns>
    /// <exception cref="ArgumentException"><paramref name="version" /> has no major, minor, and patch number.</exception>
    /// <example>Both <c>2027.0.4</c> and <c>2027.0.4-preview.1</c> return <c>27.0.4</c>.</example>
    public static Version Parse(string version)
    {
        return TryParse(version, out var productVersion)
            ? productVersion
            : throw new ArgumentException($"Cannot create the product version of the installer. The version '{version}' does not have three numbers. Use a version in the form '2027.0.4'.", nameof(version));
    }
}
