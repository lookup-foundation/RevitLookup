namespace Installer.Msi.Abstractions.Manifest;

/// <summary>
///     Provides the roles of the file sets of the installer manifest.
/// </summary>
/// <remarks>The role selects the cabinet of the files and the order in which Windows Installer installs them.</remarks>
public static class FileSetRoles
{
    /// <summary>
    ///     The assemblies of the add-in, the window, and the command line.
    /// </summary>
    public const string Payload = "payload";

    /// <summary>
    ///     The add-in manifest that Revit loads, installed after the payload it refers to.
    /// </summary>
    public const string AddinManifest = "addin";
}
