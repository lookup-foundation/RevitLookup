using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using ModularPipelines.FileSystem;

namespace Build.Pipeline.Signing;

/// <summary>
///     Represents the pipeline step that installs AzureSignTool to a temporary folder.
/// </summary>
/// <remarks>Every signing step of the run uses the executable that this step installs.</remarks>
public sealed class InstallAzureSignToolModule : Module<FilePath>
{
    // renovate: datasource=nuget depName=AzureSignTool
    private const string ToolVersion = "7.0.1";

    /// <inheritdoc />
    protected override async Task<FilePath> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var toolFolder = FolderPath.CreateTemporaryFolder();
        await context.Tools.DotNet.Tool.InstallAsync(new DotNetToolInstallOptions("AzureSignTool")
        {
            Version = ToolVersion,
            ToolPath = toolFolder.Path
        }, cancellationToken: cancellationToken);

        return toolFolder.GetFile("AzureSignTool.exe");
    }
}
