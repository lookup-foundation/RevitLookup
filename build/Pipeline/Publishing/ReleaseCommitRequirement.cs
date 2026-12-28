using Microsoft.Extensions.Options;
using ModularPipelines.Context;
using ModularPipelines.Git.Options;
using ModularPipelines.Options;
using ModularPipelines.Requirements;

namespace Build.Pipeline.Publishing;

/// <summary>
///     Represents the condition that the current commit has the tag of the release and is part of the release branch.
/// </summary>
/// <param name="publishOptions">The options that contain the version of the release.</param>
public sealed class ReleaseCommitRequirement(IOptions<PublishOptions> publishOptions) : PipelineRequirement
{
    private const string ReleaseBranch = "origin/main";

    /// <inheritdoc />
    public override async Task<RequirementDecision> EvaluateAsync(IPipelineContext context, CancellationToken cancellationToken)
    {
        var version = publishOptions.Value.Version!;
        var tagResult = await context.Tools.Git.Commands.Branches.TagAsync(
            new GitTagOptions
            {
                PointsAt = "HEAD"
            },
            new CommandExecutionOptions
            {
                Logging = CommandLoggingOptions.Silent
            }, cancellationToken);

        var tags = tagResult.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (!tags.Contains(version))
        {
            return Fail($"Cannot publish the release '{version}'. The current commit does not have this tag. Create the tag on the commit of the release.");
        }

        var ancestorResult = await context.Shell.RunAsync(
            "git",
            ["merge-base", "--is-ancestor", "HEAD", ReleaseBranch],
            new CommandExecutionOptions
            {
                ThrowOnNonZeroExitCode = false,
                Logging = CommandLoggingOptions.Silent
            }, cancellationToken);

        return When(ancestorResult.ExitCode == 0, $"Cannot publish the release '{version}'. The commit of the tag is not in the branch '{ReleaseBranch}'. Merge the commit into this branch, and create the tag there.");
    }
}
