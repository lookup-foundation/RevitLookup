using System.Diagnostics;
using Build.Wix.Eula;
using Build.Wix.Extension;
using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using ModularPipelines.FileSystem;

namespace Build.Pipeline.Packaging;

/// <summary>
///     Represents the WiX Toolset that the MSI builder runs, installed to a temporary folder.
/// </summary>
/// <remarks>Disposing the installation deletes its folder.</remarks>
internal sealed class WixInstallation : IAsyncDisposable
{
    // renovate: datasource=nuget depName=wix
    private const string ToolVersion = "7.0.0";
    private const string EulaId = "wix7";

    /// <summary>
    ///     Serializes the installations: two installations cannot write the global extension cache of the user at once.
    /// </summary>
    private static readonly SemaphoreSlim InstallationLock = new(1, 1);

    private WixInstallation(FolderPath folder)
    {
        Folder = folder;
    }

    /// <summary>
    ///     Gets the folder of <c>wix.exe</c>.
    /// </summary>
    public FolderPath Folder { get; }

    /// <summary>
    ///     Gets the environment variables of a process that runs the toolset: the <c>PATH</c> with the folder of the toolset.
    /// </summary>
    public Dictionary<string, string?> EnvironmentVariables => new()
    {
        ["PATH"] = $"{Environment.GetEnvironmentVariable("PATH")}{Path.PathSeparator}{Folder.Path}"
    };

    /// <summary>
    ///     Installs the WiX Toolset with its UI and Util extensions to a temporary folder.
    /// </summary>
    /// <param name="context">The context of the module.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous installation operation.
    ///     The task result contains the installation, which the caller disposes.
    /// </returns>
    public static async Task<WixInstallation> InstallAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var installation = new WixInstallation(FolderPath.CreateTemporaryFolder());
        await InstallationLock.WaitAsync(cancellationToken);
        try
        {
            await context.Tools.DotNet.Tool.InstallAsync(new DotNetToolInstallOptions("wix")
            {
                Version = ToolVersion,
                ToolPath = installation.Folder.Path
            }, cancellationToken: cancellationToken);

            var wixExecutable = installation.Folder.GetFile("wix.exe");
            var wixVersion = FileVersionInfo.GetVersionInfo(wixExecutable.Path).FileVersion!;

            await context.Tools.Wix.Eula.AcceptAsync(new WixEulaAcceptOptions(EulaId)
            {
                Tool = wixExecutable.Path
            }, cancellationToken: cancellationToken);

            await context.Tools.Wix.Extension.AddAsync(new WixExtensionAddOptions($"WixToolset.UI.wixext/{wixVersion}")
            {
                Tool = wixExecutable.Path,
                Global = true
            }, cancellationToken: cancellationToken);

            await context.Tools.Wix.Extension.AddAsync(new WixExtensionAddOptions($"WixToolset.Util.wixext/{wixVersion}")
            {
                Tool = wixExecutable.Path,
                Global = true
            }, cancellationToken: cancellationToken);

            return installation;
        }
        catch
        {
            await installation.DisposeAsync();
            throw;
        }
        finally
        {
            InstallationLock.Release();
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await Folder.DeleteAsync(CancellationToken.None);
    }
}
