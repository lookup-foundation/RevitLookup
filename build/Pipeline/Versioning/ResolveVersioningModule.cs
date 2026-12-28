using System.Globalization;
using Build.Pipeline.Compilation;
using Build.Pipeline.Publishing;
using Microsoft.Extensions.Options;
using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using ModularPipelines.FileSystem;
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
    // renovate: datasource=nuget depName=GitVersion.Tool
    private const string GitVersionToolVersion = "6.8.2";

    /// <inheritdoc />
    protected override async Task<ResolveVersioningResult> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var configurationsResult = await context.GetModule<ResolveConfigurationsModule>();
        var addins = AddinVersion.CreateAll(configurationsResult.Value, buildOptions.Value.Versions);

        var version = publishOptions.Value.Version;
        if (string.IsNullOrEmpty(version))
        {
            version = await CalculateVersionAsync(context, cancellationToken);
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
    ///     Calculates the version of the current commit with GitVersion.
    /// </summary>
    private static async Task<string> CalculateVersionAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var repository = await context.Tools.Git.Information.GetRequiredInfoAsync(cancellationToken);
        var toolFolder = FolderPath.CreateTemporaryFolder();
        try
        {
            await context.Tools.DotNet.Tool.InstallAsync(new DotNetToolInstallOptions("GitVersion.Tool")
            {
                Version = GitVersionToolVersion,
                ToolPath = toolFolder.Path
            }, cancellationToken: cancellationToken);

            var versionResult = await context.Shell.RunAsync(
                Path.Combine(toolFolder.Path, "dotnet-gitversion"),
                ["/nocache", "/showvariable", "SemVer"],
                new CommandExecutionOptions
                {
                    WorkingDirectory = repository.Root.Path
                }, cancellationToken);

            return versionResult.StandardOutput.Trim();
        }
        finally
        {
            toolFolder.Delete();
        }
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
