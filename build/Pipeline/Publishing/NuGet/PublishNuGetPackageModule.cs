using Build.Pipeline.Packaging.NuGet;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using ModularPipelines.FileSystem;

namespace Build.Pipeline.Publishing.NuGet;

/// <summary>
///     Represents the pipeline step that pushes the NuGet packages of the release to the NuGet feed of the organization.
/// </summary>
/// <param name="nugetOptions">The address and the token of the feed.</param>
/// <remarks>
///     <para>The feed accepts each version of a package once. The step therefore starts after the GitHub release of the commit exists.</para>
///     <para>The step skips a package whose version exists in the feed.</para>
/// </remarks>
[DependsOn<PackNuGetPackageModule>]
[DependsOn<PublishGithubModule>]
public sealed partial class PublishNuGetPackageModule(IOptions<NuGetOptions> nugetOptions) : Module
{
    /// <summary>
    ///     The line that <c>dotnet nuget push</c> writes in English after the feed accepts a package.
    /// </summary>
    /// <remarks>The line distinguishes a pushed package from a skipped one.</remarks>
    private const string PackagePushedMessage = "Your package was pushed.";

    /// <inheritdoc />
    protected override async Task ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var packagesResult = await context.GetModule<PackNuGetPackageModule>();

        foreach (var package in packagesResult.Value)
        {
            if (await PushAsync(context, package, cancellationToken))
            {
                context.Summary.KeyValue("Deployment", "NuGet", package.NameWithoutExtension);
            }
            else
            {
                LogPackageSkipped(context.Logger, package.Name);
            }
        }
    }

    /// <summary>
    ///     Pushes the package to the feed.
    /// </summary>
    /// <returns><see langword="true" /> if the feed accepted the package; <see langword="false" /> if the feed contains its version.</returns>
    private async Task<bool> PushAsync(IModuleContext context, FilePath package, CancellationToken cancellationToken)
    {
        var pushResult = await context.Tools.DotNet.NuGet.PushAsync(new DotNetNuGetPushOptions([package.Path])
        {
            Source = nugetOptions.Value.Source,
            ApiKey = nugetOptions.Value.ApiKey,
            SkipDuplicate = true,
            ForceEnglishOutput = true
        }, cancellationToken: cancellationToken);

        return pushResult.StandardOutput.Contains(PackagePushedMessage, StringComparison.Ordinal);
    }

    [LoggerMessage(LogLevel.Warning, "Package {Package} exists in the feed; the push is skipped")]
    private static partial void LogPackageSkipped(ILogger logger, string package);
}
