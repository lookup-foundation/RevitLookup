using Build.Pipeline.Packaging;
using Build.Pipeline.Signing.Vault;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModularPipelines.Context;

namespace Build.Pipeline.Signing;

/// <summary>
///     Represents the pipeline step that signs the MSI packages.
/// </summary>
/// <param name="signingOptions">The Azure Key Vault and the certificate that sign the files.</param>
[DependsOn<CreateInstallersModule>]
[DependsOn<InstallAzureSignToolModule>]
public sealed partial class SignInstallersModule(IOptions<SigningOptions> signingOptions) : Module<CommandResult>
{
    /// <inheritdoc />
    protected override async Task<CommandResult> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var toolResult = await context.GetModule<InstallAzureSignToolModule>();
        var packagesResult = await context.GetModule<CreateInstallersModule>();
        var packages = packagesResult.Value;

        LogSigningFiles(context.Logger, packages.Length);

        return await context.Tools.AzureSignTool.SignAsync(toolResult.Value, signingOptions.Value, packages.Select(package => package.File), cancellationToken);
    }

    [LoggerMessage(LogLevel.Information, "Signing {Count} files")]
    private static partial void LogSigningFiles(ILogger logger, int count);
}
