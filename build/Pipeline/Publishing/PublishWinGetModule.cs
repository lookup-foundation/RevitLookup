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
using Octokit;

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
    private const string WinGetRepositoryName = "winget-pkgs";
    private const string WinGetRepositoryBranch = "master";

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
        var releaseUrl = $"https://github.com/{context.Tools.GitHub.RepositoryInfo.Identifier}/releases/download/{versioningResult.Value.Version}";

        await SyncForkAsync(context, publishOptions.Value.WinGetToken!, cancellationToken);

        var toolFolder = FolderPath.CreateTemporaryFolder();
        try
        {
            var tool = await DownloadKomacAsync(context, toolFolder, cancellationToken);
            await SubmitPackagesAsync(context, tool, packagesResult.Value, releaseUrl, cancellationToken);
        }
        finally
        {
            toolFolder.Delete();
        }
    }

    /// <summary>
    ///     Submits the installers for each version of Revit whose package is registered.
    /// </summary>
    private async Task SubmitPackagesAsync(IModuleContext context, FilePath tool, InstallerPackage[] installerPackages, string releaseUrl, CancellationToken cancellationToken)
    {
        foreach (var packages in installerPackages.GroupBy(package => package.Addin))
        {
            var updateOptions = CreateUpdateOptions(packages.Key, packages.Select(package => package.File.Name), releaseUrl) with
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
    /// <param name="releaseUrl">The address of the assets of the GitHub release.</param>
    internal static KomacUpdateOptions CreateUpdateOptions(AddinVersion addin, IEnumerable<string> fileNames, string releaseUrl)
    {
        return new KomacUpdateOptions($"{PackageIdentifierPrefix}.{addin.RevitVersion.ToString(CultureInfo.InvariantCulture)}")
        {
            Version = addin.Version,
            Urls = [.. fileNames.Select(fileName => $"{releaseUrl}/{fileName}")],
            CreatedWith = "RevitLookup CI/CD",
            CreatedWithUrl = "https://github.com/lookup-foundation/RevitLookup",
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

    /// <summary>
    ///     Updates the fork of the WinGet account from the community repository.
    /// </summary>
    private static async Task SyncForkAsync(IModuleContext context, string token, CancellationToken cancellationToken)
    {
        var client = new GitHubClient(new ProductHeaderValue("RevitLookup"))
        {
            Credentials = new Credentials(token)
        };

        var account = await client.User.Current();
        var endpoint = new Uri($"repos/{account.Login}/{WinGetRepositoryName}/merge-upstream", UriKind.Relative);

        try
        {
            await client.Connection.Post(endpoint, new { branch = WinGetRepositoryBranch }, AcceptHeaders.StableVersionJson, cancellationToken);
            LogForkSynced(context.Logger, account.Login);
        }
        catch (ApiException exception)
        {
            LogForkSyncFailed(context.Logger, exception, account.Login);
        }
    }

    [LoggerMessage(LogLevel.Information, "Synced the {Owner}/" + WinGetRepositoryName + " fork with its upstream")]
    private static partial void LogForkSynced(ILogger logger, string owner);

    [LoggerMessage(LogLevel.Warning, "Failed to sync the {Owner}/" + WinGetRepositoryName + " fork. Komac reports an outdated fork as a missing CreateRef permission")]
    private static partial void LogForkSyncFailed(ILogger logger, Exception exception, string owner);

    [LoggerMessage(LogLevel.Warning, "The package {PackageIdentifier} is not registered in WinGet and is skipped; a person submits its first version")]
    private static partial void LogPackageNotRegistered(ILogger logger, string packageIdentifier);
}
