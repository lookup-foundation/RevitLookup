using Build.Pipeline.Versioning;
using ModularPipelines.Context;

namespace Build.Pipeline.Publishing.Changelog;

/// <summary>
///     Represents the pipeline step that formats the release notes for the GitHub release.
/// </summary>
[DependsOn<GenerateChangelogModule>]
[DependsOn<ResolveVersioningModule>]
public sealed class GenerateGitHubChangelogModule : Module<string>
{
    /// <inheritdoc />
    protected override async Task<string> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var versioningResult = await context.GetModule<ResolveVersioningModule>();
        var changelogResult = await context.GetModule<GenerateChangelogModule>();

        return AppendCompareUrl(changelogResult.Value, versioningResult.Value, context.Tools.GitHub.RepositoryInfo.Identifier!);
    }

    /// <summary>
    ///     Appends the link to the comparison with the previous release if the release notes don't contain one.
    /// </summary>
    /// <param name="changelog">The release notes.</param>
    /// <param name="versioning">The versions of the release.</param>
    /// <param name="repository">The owner and the name of the repository, separated by a slash.</param>
    internal static string AppendCompareUrl(string changelog, ResolveVersioningResult versioning, string repository)
    {
        if (versioning.PreviousVersion is null || changelog.Contains("Full changelog", StringComparison.OrdinalIgnoreCase))
        {
            return changelog;
        }

        return $"{changelog}\n\n**Full changelog**: https://github.com/{repository}/compare/{versioning.PreviousVersion}...{versioning.Version}";
    }
}
