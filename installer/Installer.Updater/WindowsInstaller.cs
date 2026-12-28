using System.Diagnostics;

namespace Installer.Updater;

/// <summary>
///     Represents <c>msiexec.exe</c>.
/// </summary>
internal sealed class WindowsInstaller : IWindowsInstaller
{
    /// <summary>
    ///     The exit code <c>ERROR_SUCCESS</c>.
    /// </summary>
    public const int Success = 0;

    /// <summary>
    ///     The exit code <c>ERROR_INSTALL_ALREADY_RUNNING</c>.
    /// </summary>
    public const int InstallationAlreadyRunning = 1618;

    /// <summary>
    ///     The exit code <c>ERROR_SUCCESS_REBOOT_REQUIRED</c>.
    /// </summary>
    public const int SuccessRestartRequired = 3010;

    /// <inheritdoc />
    /// <remarks>The installation shows no window. The updater already has the rights that the package requires.</remarks>
    public int Install(string packagePath, string logPath)
    {
        using var process = Process.Start(CreateStartInfo(packagePath, logPath))!;
        process.WaitForExit();

        return process.ExitCode;
    }

    /// <summary>
    ///     Creates the command that installs a package.
    /// </summary>
    /// <param name="packagePath">The path of the package.</param>
    /// <param name="logPath">The path of the log.</param>
    /// <returns>The command.</returns>
    public static ProcessStartInfo CreateStartInfo(string packagePath, string logPath)
    {
        return new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "msiexec.exe"), ["/i", packagePath, "/quiet", "/norestart", "/L*v", logPath])
        {
            UseShellExecute = false,
            CreateNoWindow = true
        };
    }
}
