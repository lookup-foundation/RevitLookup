using Build.Azure;
using Build.Pipeline.Signing.Vault;
using ModularPipelines.FileSystem;

namespace Build.Pipeline.Signing;

/// <summary>
///     Provides extension members for <see cref="IAzureSignTool" /> that sign the released files with the certificate of the release.
/// </summary>
public static class AzureSignToolExtensions
{
    private const string TimestampUrl = "http://timestamp.digicert.com";

    /// <summary>
    ///     Defines extensions for <see cref="IAzureSignTool" />.
    /// </summary>
    /// <param name="azureSignTool">The commands of AzureSignTool.</param>
    extension(IAzureSignTool azureSignTool)
    {
        /// <summary>
        ///     Signs the specified files with the certificate of the Azure Key Vault and a DigiCert timestamp.
        /// </summary>
        /// <param name="toolExecutable">The executable of AzureSignTool that <see cref="InstallAzureSignToolModule" /> installs.</param>
        /// <param name="signingOptions">The Azure Key Vault and the certificate that sign the files.</param>
        /// <param name="files">The files to sign.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>
        ///     A task that represents the asynchronous signing operation.
        ///     The task result contains the result of the AzureSignTool command.
        /// </returns>
        /// <remarks>The command skips a file that already has a signature. A failed signature fails the pipeline.</remarks>
        public async Task<CommandResult> SignAsync(FilePath toolExecutable, SigningOptions signingOptions, IEnumerable<FilePath> files, CancellationToken cancellationToken)
        {
            var inputFile = FilePath.GetNewTemporaryFilePath();
            try
            {
                await inputFile.WriteAsync(files.Select(file => file.Path), cancellationToken);

                return await azureSignTool.SignAsync(new AzureSignToolSignOptions
                {
                    Tool = toolExecutable.Path,
                    KeyVaultUrl = signingOptions.VaultUri,
                    KeyVaultTenantId = signingOptions.TenantId,
                    KeyVaultClientId = signingOptions.ClientId,
                    KeyVaultClientSecret = signingOptions.ClientSecret,
                    KeyVaultCertificateName = signingOptions.CertificateName,
                    TimestampRfc3161Url = TimestampUrl,
                    SkipSigned = true,
                    InputFileList = inputFile.Path
                }, cancellationToken: cancellationToken);
            }
            finally
            {
                inputFile.Delete();
            }
        }
    }
}
