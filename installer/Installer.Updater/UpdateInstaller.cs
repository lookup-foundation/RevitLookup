using System.Diagnostics;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using RevitLookup.Ipc.Updates;
using RevitLookup.Updates.Installation;
using RevitLookup.Updates.Signatures;

namespace Installer.Updater;

/// <summary>
///     Installs the downloaded update after the end of the background process.
/// </summary>
/// <param name="commandLine">The arguments of the background process.</param>
/// <param name="store">The folder with the package and the result.</param>
/// <param name="signatures">The verifier of the publisher.</param>
/// <param name="windowsInstaller">The program that installs the package.</param>
/// <param name="processes">The open Revit processes of the same version.</param>
/// <param name="logger">The logger of the installation.</param>
/// <remarks>The updater runs outside the folders that Windows Installer replaces. The next background process reads its result.</remarks>
internal sealed partial class UpdateInstaller(UpdaterCommandLine commandLine, UpdateStore store, ISignatureVerifier signatures, IWindowsInstaller windowsInstaller, RevitProcesses processes, ILogger<UpdateInstaller> logger)
{
    /// <summary>
    ///     The exit code of the updater if it didn't start Windows Installer.
    /// </summary>
    public const int Failure = 1;

    private const string LogFileName = "install.log";

    private static readonly TimeSpan ExitTimeout = TimeSpan.FromMinutes(1);

    /// <summary>
    ///     Verifies the package and installs it.
    /// </summary>
    /// <returns>The exit code of Windows Installer, or <see cref="Failure" />.</returns>
    /// <remarks>If another updater installs an update for the same version of Revit, the method ends without a result. The method blocks its thread, because the thread owns the reservation of the installation.</remarks>
    public int Run()
    {
        using var reservation = UpdateInstallation.TryBegin(commandLine.RevitVersion);
        if (reservation is null)
        {
            LogAlreadyRunning();

            return Failure;
        }

        var result = Install(Path.Combine(store.Folder, LogFileName));
        store.WriteResult(result);
        LogCompleted(result.ExitCode, result.IsPostponed);

        return result.ExitCode ?? Failure;
    }

    private InstallationResult Install(string logPath)
    {
        if (!WaitForBackgroundProcess() || processes.IsAnyOpen())
        {
            return new InstallationResult { IsPostponed = true };
        }

        try
        {
            // The open file prevents a change between the verification and the installation
            using var package = new FileStream(commandLine.PackagePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (!string.Equals(Convert.ToHexString(SHA256.HashData(package)), commandLine.Sha256, StringComparison.OrdinalIgnoreCase) || !signatures.IsSignedByPublisher(commandLine.PackagePath))
            {
                LogRejected();

                return new InstallationResult();
            }

            var exitCode = windowsInstaller.Install(commandLine.PackagePath, logPath);

            return new InstallationResult
            {
                ExitCode = exitCode,
                IsDeclined = exitCode is WindowsInstaller.UserExit or WindowsInstaller.InsufficientRights,
                IsPostponed = exitCode switch
                {
                    WindowsInstaller.InstallationAlreadyRunning or WindowsInstaller.SuccessRestartRequired => true,
                    // A person can open Revit while Windows Installer asks for the administrator rights
                    WindowsInstaller.InstallationFailure => processes.IsAnyOpen(),
                    _ => false
                }
            };
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogFailed(exception);

            return new InstallationResult();
        }
    }

    private bool WaitForBackgroundProcess()
    {
        try
        {
            using var process = Process.GetProcessById(commandLine.ProcessId);

            return process.WaitForExit(ExitTimeout);
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    [LoggerMessage(LogLevel.Information, "Another updater installs an update for the same version of Revit")]
    private partial void LogAlreadyRunning();

    [LoggerMessage(LogLevel.Error, "Package could not be verified; the installed version does not change")]
    private partial void LogRejected();

    [LoggerMessage(LogLevel.Error, "Installation failed; the installed version does not change")]
    private partial void LogFailed(Exception exception);

    [LoggerMessage(LogLevel.Information, "The installation ended with the exit code {ExitCode} (postponed: {IsPostponed})")]
    private partial void LogCompleted(int? exitCode, bool isPostponed);
}
