using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using Sourcy.DotNet;

namespace Build.Pipeline.Compilation;

/// <summary>
///     Represents the pipeline step that compiles every project of the solution for each supported Revit version.
/// </summary>
/// <remarks>The versions compile one at a time, because a restore replaces the assets file of the previous version.</remarks>
[DependsOn<ResolveConfigurationsModule>]
[DependsOn<CleanProjectsModule>(Optional = true)]
public sealed class CompileProjectsModule : Module
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var configurationsResult = await context.GetModule<ResolveConfigurationsModule>();
        var configurations = configurationsResult.Value;

        foreach (var configuration in configurations)
        {
            await context.RunSubModuleAsync(configuration, token => CompileAsync(context, configuration, token), cancellationToken);
        }
    }

    /// <summary>
    ///     Compiles the solution in the specified configuration.
    /// </summary>
    private static async Task CompileAsync(IModuleContext context, string configuration, CancellationToken cancellationToken)
    {
        await context.Tools.DotNet.BuildAsync(new DotNetBuildOptions
        {
            ProjectSolution = Solutions.RevitLookup.FullName,
            Configuration = configuration
        }, cancellationToken: cancellationToken);
    }
}
