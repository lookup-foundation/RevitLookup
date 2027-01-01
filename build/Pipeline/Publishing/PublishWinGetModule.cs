using System.Globalization;
using Build.Komac;
using Build.Pipeline.Packaging;
using Build.Pipeline.Versioning;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModularPipelines.Context;
using ModularPipelines.FileSystem;
using ModularPipelines.GitHub;
using ModularPipelines.Options;

namespace Build.Pipeline.Publishing;

/// <summary>
///     Represents the pipeline step that submits the installers of the GitHub release to the WinGet community repository.
/// </summary>
/// <param name="publishOptions">The options that contain the token of the WinGet account.</param>
/// <remarks>
///     The step updates only a registered package.
///     A person registers the <c>LookupFoundation.RevitLookup</c> package of a new version of Revit once.
/// </remarks>
[SkipIfNoGitHubToken]
[DependsOn<ResolveVersioningModule>]
[DependsOn<CreateInstallersModule>]
[DependsOn<PublishGithubModule>]
public sealed partial class PublishWinGetModule(IOptions<PublishOptions> publishOptions) : Module
{
    // renovate: datasource=github-releases depName=russellbanks/Komac
    private const string KomacVersion = "v2.17.2";

    private const string PackageIdentifierPrefix = "LookupFoundation.RevitLookup";

    /// <inheritdoc />
    protected override void Configure(ModuleConfigurationBuilder module)
    {
        module.WithSkipWhen(async (context, _) =>
        {
            if (string.IsNullOrEmpty(publishOptions.Value.WinGetToken))
            {
                return SkipDecision.Skip("The token of the WinGet account is not set");
            }

            var versioningResult = await context.GetModule<ResolveVersioningModule>();

            return SkipDecision.When(versioningResult.Value.IsPrerelease, "WinGet receives no prerelease");
        });
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var versioningResult = await context.GetModule<ResolveVersioningModule>();
        var packagesResult = await context.GetModule<CreateInstallersModule>();
        var repositoryUrl = $"https://github.com/{context.Tools.GitHub.RepositoryInfo.Identifier}";

        var toolFolder = FolderPath.CreateTemporaryFolder();
        try
        {
            var tool = await DownloadKomacAsync(context, toolFolder, cancellationToken);
            await SyncForkAsync(context, tool, cancellationToken);
            await SubmitPackagesAsync(context, tool, packagesResult.Value, repositoryUrl, versioningResult.Value.Version, cancellationToken);
        }
        finally
        {
            toolFolder.Delete();
        }
    }

    /// <summary>
    ///     Updates the fork of the WinGet account from the community repository.
    /// </summary>
    /// <remarks>If the update fails, the step writes a warning and submits the packages.</remarks>
    private async Task SyncForkAsync(IModuleContext context, FilePath tool, CancellationToken cancellationToken)
    {
        var syncResult = await context.Tools.Komac.SyncForkAsync(
            new KomacSyncForkOptions
            {
                Tool = tool.Path,
                Token = publishOptions.Value.WinGetToken
            },
            new CommandExecutionOptions
            {
                ThrowOnNonZeroExitCode = false
            }, cancellationToken);

        if (syncResult.ExitCode != 0)
        {
            LogForkSyncFailed(context.Logger);
        }
    }

    /// <summary>
    ///     Submits the installers for each version of Revit whose package is registered.
    /// </summary>
    private async Task SubmitPackagesAsync(IModuleContext context, FilePath tool, InstallerPackage[] installerPackages, string repositoryUrl, string releaseVersion, CancellationToken cancellationToken)
    {
        foreach (var packages in installerPackages.GroupBy(package => package.Addin))
        {
            var updateOptions = CreateUpdateOptions(packages.Key, packages.Select(package => package.File.Name), repositoryUrl, releaseVersion) with
            {
                Tool = tool.Path,
                Token = publishOptions.Value.WinGetToken
            };

            if (!await IsRegisteredAsync(context, updateOptions, cancellationToken))
            {
                LogPackageNotRegistered(context.Logger, updateOptions.PackageIdentifier);
                continue;
            }

            await context.Tools.Komac.UpdateAsync(updateOptions, cancellationToken: cancellationToken);
            context.Summary.KeyValue("Deployment", "WinGet", $"{updateOptions.PackageIdentifier} {updateOptions.Version}");
        }
    }

    /// <summary>
    ///     Creates the options that submit the installers for one version of Revit.
    /// </summary>
    /// <param name="addin">The version of the add-in.</param>
    /// <param name="fileNames">The file names of the installers.</param>
    /// <param name="repositoryUrl">The address of the repository on GitHub.</param>
    /// <param name="releaseVersion">The version of the GitHub release with the installers.</param>
    private static KomacUpdateOptions CreateUpdateOptions(AddinVersion addin, IEnumerable<string> fileNames, string repositoryUrl, string releaseVersion)
    {
        return new KomacUpdateOptions($"{PackageIdentifierPrefix}.{addin.RevitVersion.ToString(CultureInfo.InvariantCulture)}")
        {
            Version = addin.Version,
            Urls = [.. fileNames.Select(fileName => $"{repositoryUrl}/releases/download/{releaseVersion}/{fileName}")],
            CreatedWith = "RevitLookup CI/CD",
            CreatedWithUrl = repositoryUrl,
            Submit = true
        };
    }

    /// <summary>
    ///     Determines whether the WinGet community repository contains the package.
    /// </summary>
    private static async Task<bool> IsRegisteredAsync(IModuleContext context, KomacUpdateOptions updateOptions, CancellationToken cancellationToken)
    {
        var versionsResult = await context.Tools.Komac.ListVersionsAsync(
            new KomacListVersionsOptions(updateOptions.PackageIdentifier)
            {
                Tool = updateOptions.Tool,
                Token = updateOptions.Token
            },
            new CommandExecutionOptions
            {
                ThrowOnNonZeroExitCode = false,
                Logging = CommandLoggingOptions.Silent
            }, cancellationToken);

        return versionsResult.ExitCode == 0;
    }

    /// <summary>
    ///     Downloads the Windows executable of Komac to the specified folder.
    /// </summary>
    private static async Task<FilePath> DownloadKomacAsync(IModuleContext context, FolderPath folder, CancellationToken cancellationToken)
    {
        var url = new Uri($"https://github.com/russellbanks/Komac/releases/download/{KomacVersion}/komac-{KomacVersion.TrimStart('v')}-x86_64-pc-windows-msvc.exe");

        return await context.Network.Downloader.DownloadFileAsync(new DownloadFileOptions(url)
        {
            SavePath = folder.GetFile("komac.exe").Path
        }, cancellationToken);
    }

    [LoggerMessage(LogLevel.Warning, "Failed to sync the fork of the WinGet community repository. Komac reports an outdated fork as a missing CreateRef permission")]
    private static partial void LogForkSyncFailed(ILogger logger);

    [LoggerMessage(LogLevel.Warning, "The package {PackageIdentifier} is not registered in WinGet and is skipped; a person submits its first version")]
    private static partial void LogPackageNotRegistered(ILogger logger, string packageIdentifier);
}
