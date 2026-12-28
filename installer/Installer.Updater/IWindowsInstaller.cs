namespace Installer.Updater;

/// <summary>
///     Defines a contract that installs a package.
/// </summary>
internal interface IWindowsInstaller
{
    /// <summary>
    ///     Installs a package and waits for the result.
    /// </summary>
    /// <param name="packagePath">The path of the package.</param>
    /// <param name="logPath">The path of the log.</param>
    /// <returns>The exit code of Windows Installer.</returns>
    int Install(string packagePath, string logPath);
}
