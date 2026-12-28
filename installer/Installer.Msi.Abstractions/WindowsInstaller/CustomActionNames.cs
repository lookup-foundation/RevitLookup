namespace Installer.Msi.Abstractions.WindowsInstaller;

/// <summary>
///     Provides the names of the custom actions of the packages.
/// </summary>
/// <remarks>A name is the identifier of the custom action in the package, its entry point in the library, and the property that contains the directory of the add-in.</remarks>
public static class CustomActionNames
{
    /// <summary>
    ///     Stops the installation if a running Revit uses the installed add-in.
    /// </summary>
    public const string CheckRunningRevit = "CheckRunningRevit";

    /// <summary>
    ///     Ends the window, the background process, and the MCP server of the installed add-in.
    /// </summary>
    public const string EndRunningApplications = "EndRunningApplications";
}
