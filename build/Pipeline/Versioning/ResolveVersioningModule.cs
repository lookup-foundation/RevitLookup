using System.Globalization;
using Build.Pipeline.Compilation;
using Build.Pipeline.Publishing;
using Microsoft.Extensions.Options;
using ModularPipelines.Context;
using ModularPipelines.Git.Options;
using ModularPipelines.Options;

namespace Build.Pipeline.Versioning;

/// <summary>
///     Represents the pipeline step that resolves the version of the release and the version of the add-in for each version of Revit.
/// </summary>
/// <param name="buildOptions">The options that list the versions of the add-in.</param>
/// <param name="publishOptions">The options that contain the version of the release.</param>
/// <remarks>If <see cref="PublishOptions.Version" /> is set, the step uses that value; otherwise, GitVersion calculates the version from the Git history.</remarks>
[DependsOn<ResolveConfigurationsModule>]
public sealed class ResolveVersioningModule(IOptions<BuildOptions> buildOptions, IOptions<PublishOptions> publishOptions) : Module<ResolveVersioningResult>
{
    /// <inheritdoc />
    protected override async Task<ResolveVersioningResult> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var configurationsResult = await context.GetModule<ResolveConfigurationsModule>();
        var addins = AddinVersion.CreateAll(configurationsResult.Value, buildOptions.Value.Versions);

        var version = publishOptions.Value.Version;
        if (string.IsNullOrEmpty(version))
        {
            var gitVersioning = await context.Tools.Git.Versioning.GetVersioningInformationAsync(cancellationToken);
            version = gitVersioning.SemVer!;
        }

        context.Summary.KeyValue("Build", "Version", version);
        foreach (var addin in addins)
        {
            context.Summary.KeyValue("Build", $"Version for Revit {addin.RevitVersion.ToString(CultureInfo.InvariantCulture)}", addin.Version);
        }

        return new ResolveVersioningResult
        {
            Version = version,
            PreviousVersion = await FetchPreviousVersionAsync(context, cancellationToken),
            Addins = addins
        };
    }

    /// <summary>
    ///     Gets the closest tag of the commits before the current one, or <see langword="null" /> if none of them has a tag.
    /// </summary>
    private static async Task<string?> FetchPreviousVersionAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var describeResult = await context.Tools.Git.Commands.History.DescribeAsync(
            new GitDescribeOptions
            {
                Tags = true,
                Abbrev = "0",
                Arguments = ["HEAD^"]
            },
            new CommandExecutionOptions
            {
                ThrowOnNonZeroExitCode = false,
                Logging = CommandLoggingOptions.Silent
            }, cancellationToken);

        var previousVersion = describeResult.StandardOutput.Trim();

        return previousVersion.Length > 0 ? previousVersion : null;
    }
}
