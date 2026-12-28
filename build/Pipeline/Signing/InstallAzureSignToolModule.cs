using Build.Pipeline.Signing.Vault;
using Microsoft.Extensions.Options;
using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using ModularPipelines.FileSystem;

namespace Build.Pipeline.Signing;

/// <summary>
///     Represents the pipeline step that installs AzureSignTool to a temporary folder.
/// </summary>
/// <param name="signingOptions">The Azure Key Vault that stores the certificate.</param>
/// <remarks>
///     Every signing step of the run uses the executable that this step installs.
///     If the options contain no Azure Key Vault, the pipeline skips this step and the signing steps. The <c>publish</c> stage requires the vault.
/// </remarks>
public sealed class InstallAzureSignToolModule(IOptions<SigningOptions> signingOptions) : Module<FilePath>
{
    // renovate: datasource=nuget depName=AzureSignTool
    private const string ToolVersion = "7.0.1";

    /// <inheritdoc />
    protected override void Configure(ModuleConfigurationBuilder module)
    {
        module.WithSkipWhen(_ => string.IsNullOrWhiteSpace(signingOptions.Value.VaultUri), "The files remain unsigned: the option 'Signing:VaultUri' is empty");
    }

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
