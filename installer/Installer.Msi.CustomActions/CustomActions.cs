using System.Runtime.InteropServices;
using Installer.Msi.Abstractions.WindowsInstaller;
using Installer.Msi.CustomActions.Installation;
using Installer.Msi.CustomActions.Session;
using Windows.Win32.Foundation;
using Windows.Win32.System.ApplicationInstallationAndServicing;

namespace Installer.Msi.CustomActions;

/// <summary>
///     Provides the entry points of the custom actions that Windows Installer calls in the library.
/// </summary>
/// <remarks>A custom action returns <c>ERROR_INSTALL_FAILURE</c> to stop the installation. Windows Installer then rolls the installation back.</remarks>
internal static class CustomActions
{
    /// <summary>
    ///     The property that contains the data of a deferred custom action.
    /// </summary>
    private const string CustomActionDataProperty = "CustomActionData";

    /// <summary>
    ///     Runs the <see cref="CustomActionNames.CheckRunningRevit" /> custom action.
    /// </summary>
    /// <param name="handle">The handle of the installation session.</param>
    /// <returns><c>ERROR_SUCCESS</c> if the installation continues; otherwise, <c>ERROR_INSTALL_FAILURE</c>.</returns>
    [UnmanagedCallersOnly(EntryPoint = CustomActionNames.CheckRunningRevit)]
    internal static uint CheckRunningRevit(MSIHANDLE handle)
    {
        return Run(handle, CustomActionNames.CheckRunningRevit, CheckRunningRevit);
    }

    /// <summary>
    ///     Runs the <see cref="CustomActionNames.EndRunningApplications" /> custom action.
    /// </summary>
    /// <param name="handle">The handle of the installation session.</param>
    /// <returns><c>ERROR_SUCCESS</c> if the installation continues; otherwise, <c>ERROR_INSTALL_FAILURE</c>.</returns>
    [UnmanagedCallersOnly(EntryPoint = CustomActionNames.EndRunningApplications)]
    internal static uint EndRunningApplications(MSIHANDLE handle)
    {
        return Run(handle, CustomActionDataProperty, static (session, addin) => CheckRunningRevit(session, addin) && EndRunningApplications(session, addin));
    }

    /// <summary>
    ///     Checks that no Revit uses the installed add-in.
    /// </summary>
    private static bool CheckRunningRevit(InstallerSession session, InstalledAddin addin)
    {
        if (!addin.IsLoadedInRevit())
        {
            return true;
        }

        session.ReportError($"Revit {addin.RevitVersion} uses RevitLookup. Close Revit {addin.RevitVersion} and try again.");

        return false;
    }

    /// <summary>
    ///     Ends the processes that run an executable of the installed add-in.
    /// </summary>
    private static bool EndRunningApplications(InstallerSession session, InstalledAddin addin)
    {
        if (addin.TryEndApplications(out var runningApplication))
        {
            return true;
        }

        session.ReportError($"The process {runningApplication} of RevitLookup for Revit {addin.RevitVersion} is still running. End it in Task Manager and try again.");

        return false;
    }

    /// <summary>
    ///     Runs a custom action for the add-in in the directory from the specified property, and writes a failure to the installation log.
    /// </summary>
    private static uint Run(MSIHANDLE handle, string directoryProperty, Func<InstallerSession, InstalledAddin, bool> action)
    {
        var session = new InstallerSession(handle);
        try
        {
            var addin = new InstalledAddin(session.GetProperty(directoryProperty));

            return action(session, addin) ? (uint)WIN32_ERROR.ERROR_SUCCESS : (uint)WIN32_ERROR.ERROR_INSTALL_FAILURE;
        }
        catch (Exception exception)
        {
            session.Log($"Custom action failed (HRESULT 0x{exception.HResult:X8}): {exception}");

            return (uint)WIN32_ERROR.ERROR_INSTALL_FAILURE;
        }
    }
}
