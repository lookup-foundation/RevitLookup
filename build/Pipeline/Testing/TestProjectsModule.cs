using Build.Pipeline.Compilation;
using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using Sourcy.DotNet;

namespace Build.Pipeline.Testing;

/// <summary>
///     Represents the pipeline step that runs every test project of the solution in the <c>Release</c> configuration.
/// </summary>
/// <remarks>A test run longer than <see cref="TestRunTimeout" /> stops and fails the step.</remarks>
[DependsOn<CompileProjectsModule>(Optional = true)]
public sealed class TestProjectsModule : Module
{
    /// <summary>
    ///     The longest time of the test run of all test projects, in the format of the <c>--timeout</c> option of <c>dotnet test</c>.
    /// </summary>
    /// <remarks>
    ///     The slowest measured run on a runner of the workflow needs seven minutes, and the limit is twice this time.
    ///     The limit of one test of the window is seven minutes.
    ///     If a test never ends, the run reports its name before the run stops.
    /// </remarks>
    private const string TestRunTimeout = "14m";

    /// <inheritdoc />
    protected override async Task ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        await context.Tools.DotNet.TestAsync(new DotNetTestOptions
        {
            Solution = Solutions.RevitLookup.FullName,
            Configuration = "Release",
            Timeout = TestRunTimeout
        }, cancellationToken: cancellationToken);
    }
}
