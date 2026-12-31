using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.ApplicationInstallationAndServicing;

namespace Installer.Updater;

/// <summary>
///     Represents the Windows Installer of the operating system.
/// </summary>
internal sealed class WindowsInstaller : IWindowsInstaller
{
    /// <summary>
    ///     The exit code <c>ERROR_SUCCESS</c>.
    /// </summary>
    public const int Success = (int)WIN32_ERROR.ERROR_SUCCESS;

    /// <summary>
    ///     The exit code <c>ERROR_INSTALL_USEREXIT</c>.
    /// </summary>
    /// <remarks>A person can cancel only the question about the administrator rights, because the installation shows no other window.</remarks>
    public const int UserExit = (int)WIN32_ERROR.ERROR_INSTALL_USEREXIT;

    /// <summary>
    ///     The exit code <c>ERROR_INSTALL_FAILURE</c>.
    /// </summary>
    /// <remarks>The package returns it if an open Revit uses RevitLookup.</remarks>
    public const int InstallationFailure = (int)WIN32_ERROR.ERROR_INSTALL_FAILURE;

    /// <summary>
    ///     The exit code <c>ERROR_INSTALL_ALREADY_RUNNING</c>.
    /// </summary>
    public const int InstallationAlreadyRunning = (int)WIN32_ERROR.ERROR_INSTALL_ALREADY_RUNNING;

    /// <summary>
    ///     The message code 1925 of Windows Installer for an installation for all users without administrator rights.
    /// </summary>
    public const int InsufficientRights = 1925;

    /// <summary>
    ///     The exit code <c>ERROR_SUCCESS_REBOOT_REQUIRED</c>.
    /// </summary>
    public const int SuccessRestartRequired = (int)WIN32_ERROR.ERROR_SUCCESS_REBOOT_REQUIRED;

    /// <inheritdoc />
    /// <remarks>
    ///     Windows Installer requests the administrator rights for a package that installs for all users, and the updater runs without them.
    ///     The option <c>/quiet</c> of <c>msiexec.exe</c> suppresses this question. The <see href="https://learn.microsoft.com/windows/win32/api/msi/nf-msi-msisetinternalui">interface level</see> of this method shows the question and no other window.
    /// </remarks>
    public int Install(string packagePath, string logPath)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(8))
        {
            throw new PlatformNotSupportedException();
        }

        // Windows Installer combines the levels, and the metadata of Windows omits the attribute of the flags
        // ReSharper disable once BitwiseOperatorOnEnumWithoutFlags
        InstallerMethods.MsiSetInternalUI(INSTALLUILEVEL.INSTALLUILEVEL_NONE | INSTALLUILEVEL.INSTALLUILEVEL_UACONLY);

        InstallerMethods.MsiEnableLog(INSTALLLOGMODE.INSTALLLOGMODE_VERBOSE, logPath, 0);

        return (int)InstallerMethods.MsiInstallProduct(packagePath, "REBOOT=ReallySuppress");
    }
}
