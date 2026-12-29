using Build.Pipeline.Packaging;
using Build.Pipeline.Publishing.Changelog;
using Build.Pipeline.Signing;
using Build.Pipeline.Testing;
using Build.Pipeline.Versioning;
using Microsoft.Extensions.Logging;
using ModularPipelines.Context;
using ModularPipelines.FileSystem;
using ModularPipelines.GitHub;
using Octokit;

namespace Build.Pipeline.Publishing;

/// <summary>
///     Represents the pipeline step that publishes the installers, the bundle, and the release notes to GitHub Releases.
/// </summary>
/// <remarks>If the release of the version exists on the same commit, the step uploads only the missing assets of the release.</remarks>
[SkipIfNoGitHubToken]
[DependsOn<ResolveVersioningModule>]
[DependsOn<TestProjectsModule>]
[DependsOn<TestInstallersModule>]
[DependsOn<TestNuGetPackageModule>]
[DependsOn<SignAssembliesModule>]
[DependsOn<CreateInstallersModule>]
[DependsOn<SignInstallersModule>]
[DependsOn<CreateBundleModule>]
[DependsOn<GenerateGitHubChangelogModule>]
public sealed partial class PublishGithubModule : Module
{
    private const string DiscussionCategory = "Announcements";
    private const string UploadedAssetState = "uploaded";

    /// <inheritdoc />
    protected override async Task ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var versioningResult = await context.GetModule<ResolveVersioningModule>();
        var packagesResult = await context.GetModule<CreateInstallersModule>();
        var bundleResult = await context.GetModule<CreateBundleModule>();
        var changelogResult = await context.GetModule<GenerateGitHubChangelogModule>();

        FilePath[] targetFiles =
        [
            .. packagesResult.Value.Select(package => package.File),
            bundleResult.Value
        ];

        var repository = await context.Tools.Git.Information.GetRequiredInfoAsync(cancellationToken);
        var release = await GetOrCreateReleaseAsync(context, versioningResult.Value, changelogResult.Value, repository.LastCommitSha!);
        var uploadedAssets = await DeleteIncompleteAssetsAsync(context, release);
        var uploadTasks = targetFiles
            .Where(file => !uploadedAssets.Contains(file.Name))
            .Select(file => UploadAsync(context, release, file, cancellationToken));

        await Task.WhenAll(uploadTasks);

        context.Summary.KeyValue("Deployment", "GitHub", release.HtmlUrl);
    }

    /// <summary>
    ///     Gets the release of the version, or creates it on the current commit.
    /// </summary>
    /// <remarks>A release of the version on another commit fails the run.</remarks>
    private static async Task<Release> GetOrCreateReleaseAsync(IModuleContext context, ResolveVersioningResult versioning, string changelog, string currentCommit)
    {
        var repositoryInfo = context.Tools.GitHub.RepositoryInfo;
        var releases = context.Tools.GitHub.Client.Repository.Release;

        try
        {
            var release = await releases.Get(repositoryInfo.Owner, repositoryInfo.RepositoryName, versioning.Version);
            var releaseCommit = await context.Tools.GitHub.Client.Repository.Commit.GetSha1(repositoryInfo.Owner, repositoryInfo.RepositoryName, versioning.Version);
            if (releaseCommit != currentCommit)
            {
                throw new InvalidOperationException($"Cannot publish the release '{versioning.Version}'. The release exists on the commit '{releaseCommit}'. Publish the current commit as a new version.");
            }

            LogReleaseExists(context.Logger, versioning.Version);

            return release;
        }
        catch (NotFoundException)
        {
            var newRelease = new NewRelease(versioning.Version)
            {
                Name = versioning.Version,
                Body = changelog,
                TargetCommitish = currentCommit,
                Prerelease = versioning.IsPrerelease,
                DiscussionCategoryName = versioning.IsPrerelease ? null : DiscussionCategory
            };

            return await releases.Create(repositoryInfo.Owner, repositoryInfo.RepositoryName, newRelease);
        }
    }

    /// <summary>
    ///     Deletes the assets of the release that an interrupted upload did not complete.
    /// </summary>
    /// <returns>The names of the uploaded assets of the release.</returns>
    private static async Task<HashSet<string>> DeleteIncompleteAssetsAsync(IModuleContext context, Release release)
    {
        var repositoryInfo = context.Tools.GitHub.RepositoryInfo;
        var uploadedAssets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var asset in release.Assets)
        {
            if (asset.State == UploadedAssetState)
            {
                uploadedAssets.Add(asset.Name);
                continue;
            }

            LogIncompleteAssetDeleting(context.Logger, asset.Name);
            await context.Tools.GitHub.Client.Repository.Release.DeleteAsset(repositoryInfo.Owner, repositoryInfo.RepositoryName, asset.Id);
        }

        return uploadedAssets;
    }

    /// <summary>
    ///     Uploads the file as an asset of the release.
    /// </summary>
    private static async Task UploadAsync(IModuleContext context, Release release, FilePath file, CancellationToken cancellationToken)
    {
        LogAssetUploading(context.Logger, file.Name);

        await using var stream = file.GetStream(FileAccess.Read);
        var asset = new ReleaseAssetUpload
        {
            ContentType = "application/octet-stream",
            FileName = file.Name,
            RawData = stream
        };

        await context.Tools.GitHub.Client.Repository.Release.UploadAsset(release, asset, cancellationToken);
    }

    [LoggerMessage(LogLevel.Information, "Uploading the release asset {Asset}")]
    private static partial void LogAssetUploading(ILogger logger, string asset);

    [LoggerMessage(LogLevel.Information, "Release {Version} exists; the missing assets are uploaded")]
    private static partial void LogReleaseExists(ILogger logger, string version);

    [LoggerMessage(LogLevel.Information, "Deleting the incomplete release asset {Asset}")]
    private static partial void LogIncompleteAssetDeleting(ILogger logger, string asset);
}
