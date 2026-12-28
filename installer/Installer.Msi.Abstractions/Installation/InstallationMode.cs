namespace Installer.Msi.Abstractions.Installation;

/// <summary>
///     Determines who the package installs RevitLookup for.
/// </summary>
/// <remarks>The file name of the package contains the name of the mode. The released versions of RevitLookup find their update by this name.</remarks>
public enum InstallationMode
{
    /// <summary>
    ///     Installs for the current user without administrator rights.
    /// </summary>
    SingleUser,

    /// <summary>
    ///     Installs for all users of the computer.
    /// </summary>
    MultiUser
}
