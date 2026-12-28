using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Installer.Msi.CustomActions.Installation;

/// <summary>
///     Represents the installed RevitLookup for one version of Revit and the processes that use its files.
/// </summary>
/// <param name="directory">The directory that contains <c>RevitLookup.addin</c>, for example <c>%APPDATA%\Autodesk\Revit\Addins\2027</c>.</param>
/// <remarks>A process belongs to the installation if its executable is in the directory. RevitLookup for another version of Revit has processes with the same names in another directory.</remarks>
internal sealed class InstalledAddin(string directory)
{
    private const string RevitProcessName = "Revit";

    /// <summary>
    ///     The time that the <see href="https://learn.microsoft.com/windows/win32/api/restartmanager/ne-restartmanager-rm_shutdown_type">Restart Manager</see> gives an application to exit.
    /// </summary>
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(30);

    private readonly DirectoryInfo _folder = new(Path.Combine(directory, "RevitLookup"));

    /// <summary>
    ///     Gets the version of Revit, which is the name of the directory.
    /// </summary>
    public string RevitVersion => _folder.Parent!.Name;

    /// <summary>
    ///     Determines whether a running Revit uses the assembly of the add-in.
    /// </summary>
    /// <returns><see langword="true" /> if a Revit runs and the assembly is in use; otherwise, <see langword="false" />.</returns>
    /// <remarks>
    ///     Revit maps a loaded assembly, and another process cannot open the file for writing until Revit exits.
    ///     A Revit that started before the installation of the add-in doesn't use the assembly.
    ///     If the caller has no write access to the assembly, the method returns <see langword="false" />. The deferred custom action of an installation for all users has the access.
    /// </remarks>
    public bool IsLoadedInRevit()
    {
        var revitProcesses = Process.GetProcessesByName(RevitProcessName);
        try
        {
            return revitProcesses.Length > 0 && IsInUse(Path.Combine(_folder.FullName, "RevitLookup.dll"));
        }
        finally
        {
            foreach (var process in revitProcesses)
            {
                process.Dispose();
            }
        }
    }

    /// <summary>
    ///     Ends every process that runs an executable of the add-in: the window, the background process, and the MCP server.
    /// </summary>
    /// <param name="runningApplication">When this method returns, contains the file name of the executable whose process is still running, if the method returns <see langword="false" />.</param>
    /// <returns><see langword="true" /> if no process is running; otherwise, <see langword="false" />.</returns>
    public bool TryEndApplications([NotNullWhen(false)] out string? runningApplication)
    {
        runningApplication = null;
        if (!_folder.Exists)
        {
            return true;
        }

        foreach (var executable in _folder.EnumerateFiles("*.exe", SearchOption.AllDirectories))
        {
            foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(executable.Name)))
            {
                using (process)
                {
                    if (!IsEnded(process, executable))
                    {
                        runningApplication = executable.Name;
                    }
                }
            }
        }

        return runningApplication is null;
    }

    /// <summary>
    ///     Ends the process if it runs the executable, and waits for its exit.
    /// </summary>
    /// <remarks>
    ///     A process with the same name that runs another executable continues to run.
    ///     The installation for the current user ignores the processes of other accounts, because they run the executables from their own folders.
    /// </remarks>
    private static bool IsEnded(Process process, FileInfo executable)
    {
        try
        {
            if (!string.Equals(process.GetExecutablePath(), executable.FullName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            process.Kill();

            return process.WaitForExit(ShutdownTimeout);
        }
        catch (InvalidOperationException)
        {
            // The process already ended
            return true;
        }
        catch (Win32Exception)
        {
            // A process with administrator rights denies the termination
            return false;
        }
    }

    /// <summary>
    ///     Determines whether another process prevents the replacement of the file.
    /// </summary>
    private static bool IsInUse(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);

            return false;
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException or UnauthorizedAccessException)
        {
            return false;
        }
        catch (IOException)
        {
            return true;
        }
    }
}
