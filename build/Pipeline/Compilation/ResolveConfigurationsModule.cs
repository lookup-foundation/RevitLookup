using Build.Pipeline.Versioning;
using Microsoft.VisualStudio.SolutionPersistence.Serializer;
using ModularPipelines.Context;
using Sourcy.DotNet;

namespace Build.Pipeline.Compilation;

/// <summary>
///     Represents the pipeline step that reads the <c>Release</c> configurations of the supported Revit versions from the solution.
/// </summary>
/// <remarks>The step returns the names that start with <c>Release.R</c>, for example, <c>Release.R27</c>.</remarks>
public sealed class ResolveConfigurationsModule : Module<string[]>
{
    /// <inheritdoc />
    protected override async Task<string[]> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var solution = await SolutionSerializers.SlnXml.OpenAsync(Solutions.RevitLookup.FullName, cancellationToken);
        var configurations = solution.BuildTypes
            .Where(configuration => configuration.StartsWith(RevitConfiguration.ReleasePrefix, StringComparison.Ordinal))
            .ToArray();

        if (configurations.Length == 0)
        {
            throw new InvalidOperationException("Cannot compile the projects. The solution has no configuration of a Revit version. Add a configuration to RevitLookup.slnx, for example, Release.R27.");
        }

        return configurations;
    }
}
