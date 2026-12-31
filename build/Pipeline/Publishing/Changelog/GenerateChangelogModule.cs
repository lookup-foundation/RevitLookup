using System.Text.RegularExpressions;
using Build.Pipeline.Versioning;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModularPipelines.Context;
using Octokit;

namespace Build.Pipeline.Publishing.Changelog;

/// <summary>
///     Represents the pipeline step that resolves the release notes of the version.
/// </summary>
/// <param name="publishOptions">The options that locate the changelog.</param>
/// <remarks>
///     The step reads the release notes from the section of the version in <see cref="PublishOptions.ChangelogFile" />.
///     If the changelog has no section of a release, the step fails.
///     If the changelog has no section of a prerelease, GitHub generates the release notes.
/// </remarks>
[DependsOn<ResolveVersioningModule>]
public sealed partial class GenerateChangelogModule(IOptions<PublishOptions> publishOptions) : Module<string>
{
    private const string HeadingPrefix = "# ";

    /// <inheritdoc />
    protected override async Task<string> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var versioningResult = await context.GetModule<ResolveVersioningModule>();
        var versioning = versioningResult.Value;

        var repository = await context.Tools.Git.Information.GetRequiredInfoAsync(cancellationToken);
        var changelogFile = repository.Root.GetFile(publishOptions.Value.ChangelogFile);
        var changelog = await changelogFile.ReadAsync(cancellationToken);

        var section = FindSection(changelog, versioning.Version);
        if (section is not null)
        {
            return section;
        }

        if (!versioning.IsPrerelease)
        {
            throw new InvalidOperationException($"Cannot publish the release '{versioning.Version}'. The file '{publishOptions.Value.ChangelogFile}' has no section of this version. Add the section with the heading '# **{versioning.Version}**' to the commit of the release.");
        }

        LogSectionNotFound(context.Logger, versioning.Version);

        return await GenerateReleaseNotesAsync(context, versioning);
    }

    /// <summary>
    ///     Finds the text below the first-level heading that contains the specified version.
    /// </summary>
    /// <param name="changelog">The content of the changelog.</param>
    /// <param name="version">The version of the release.</param>
    /// <returns>The text before the next first-level heading, or <see langword="null" /> if the changelog has no heading of the version or the section is empty.</returns>
    /// <example>The version <c>2027.0.4</c> matches the heading <c># **2027.0.4**</c> and does not match <c># **2027.0.4-preview.1**</c>.</example>
    private static string? FindSection(string changelog, string version)
    {
        var headingPattern = $@"(?<![\w.-]){Regex.Escape(version)}(?![\w.-])";
        var section = changelog
            .ReplaceLineEndings("\n")
            .Split('\n')
            .SkipWhile(line => !line.StartsWith(HeadingPrefix, StringComparison.Ordinal) || !Regex.IsMatch(line, headingPattern))
            .Skip(1)
            .TakeWhile(line => !line.StartsWith(HeadingPrefix, StringComparison.Ordinal));

        var text = string.Join('\n', section).Trim();

        return text.Length > 0 ? text : null;
    }

    /// <summary>
    ///     Generates the release notes of the version with the GitHub API.
    /// </summary>
    private static async Task<string> GenerateReleaseNotesAsync(IModuleContext context, ResolveVersioningResult versioning)
    {
        var repositoryInfo = context.Tools.GitHub.RepositoryInfo;
        var releaseNotes = await context.Tools.GitHub.Client.Repository.Release.GenerateReleaseNotes(repositoryInfo.Owner, repositoryInfo.RepositoryName, new GenerateReleaseNotesRequest(versioning.Version)
        {
            PreviousTagName = versioning.PreviousVersion
        });

        return releaseNotes.Body;
    }

    [LoggerMessage(LogLevel.Warning, "The changelog has no section of the version {Version}; GitHub generates the release notes")]
    private static partial void LogSectionNotFound(ILogger logger, string version);
}
