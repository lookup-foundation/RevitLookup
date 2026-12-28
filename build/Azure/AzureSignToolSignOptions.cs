using ModularPipelines.Attributes;

namespace Build.Azure;

/// <summary>
///     Represents the options of the <c>azuresigntool sign</c> command.
/// </summary>
/// <seealso href="https://github.com/vcsjones/AzureSignTool#usage">AzureSignTool usage</seealso>
[PublicAPI]
[CliSubCommand("sign")]
public sealed record AzureSignToolSignOptions : AzureSignToolOptions
{
    /// <summary>
    ///     Gets or initializes the URL of the Azure Key Vault that stores the certificate.
    /// </summary>
    /// <example><c>https://contoso.vault.azure.net</c>.</example>
    [CliOption("--azure-key-vault-url")]
    public string? KeyVaultUrl { get; init; }

    /// <summary>
    ///     Gets or initializes the identifier of the Microsoft Entra tenant of the vault.
    /// </summary>
    [CliOption("--azure-key-vault-tenant-id")]
    public string? KeyVaultTenantId { get; init; }

    /// <summary>
    ///     Gets or initializes the client identifier of the application that reads the vault.
    /// </summary>
    [CliOption("--azure-key-vault-client-id")]
    public string? KeyVaultClientId { get; init; }

    /// <summary>
    ///     Gets or initializes the client secret of the application that reads the vault.
    /// </summary>
    [CliOption("--azure-key-vault-client-secret")]
    public string? KeyVaultClientSecret { get; init; }

    /// <summary>
    ///     Gets or initializes an access token that authenticates to the vault in place of the client credentials.
    /// </summary>
    [CliOption("--azure-key-vault-accesstoken")]
    public string? KeyVaultAccessToken { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the managed identity of the machine authenticates to the vault.
    /// </summary>
    [CliFlag("--azure-key-vault-managed-identity")]
    public bool? KeyVaultManagedIdentity { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the certificate in the vault.
    /// </summary>
    [CliOption("--azure-key-vault-certificate")]
    public string? KeyVaultCertificateName { get; init; }

    /// <summary>
    ///     Gets or initializes the description that Windows shows for the signed content.
    /// </summary>
    [CliOption("--description")]
    public string? Description { get; init; }

    /// <summary>
    ///     Gets or initializes the URL that Windows shows for the signed content.
    /// </summary>
    [CliOption("--description-url")]
    public string? DescriptionUrl { get; init; }

    /// <summary>
    ///     Gets or initializes the URL of the RFC 3161 timestamp server.
    /// </summary>
    /// <remarks>The option excludes <see cref="TimestampAuthenticodeUrl" />.</remarks>
    [CliOption("--timestamp-rfc3161")]
    public string? TimestampRfc3161Url { get; init; }

    /// <summary>
    ///     Gets or initializes the URL of the Authenticode timestamp server.
    /// </summary>
    /// <remarks>The option excludes <see cref="TimestampRfc3161Url" />.</remarks>
    [CliOption("--timestamp-authenticode")]
    public string? TimestampAuthenticodeUrl { get; init; }

    /// <summary>
    ///     Gets or initializes the digest algorithm the timestamp server signs with.
    /// </summary>
    [CliOption("--timestamp-digest")]
    public string? TimestampDigest { get; init; }

    /// <summary>
    ///     Gets or initializes the digest algorithm the files are hashed with.
    /// </summary>
    [CliOption("--file-digest")]
    public string? FileDigest { get; init; }

    /// <summary>
    ///     Gets or initializes the paths of the additional certificates the signature includes.
    /// </summary>
    [CliOption("--additional-certificates")]
    public string[]? AdditionalCertificates { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the command writes verbose output.
    /// </summary>
    [CliFlag("--verbose")]
    public bool? Verbose { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the command writes only errors.
    /// </summary>
    [CliFlag("--quiet")]
    public bool? Quiet { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the command signs the remaining files after a file fails.
    /// </summary>
    [CliFlag("--continue-on-error")]
    public bool? ContinueOnError { get; init; }

    /// <summary>
    ///     Gets or initializes the path of a text file that lists the files to sign, one path per line.
    /// </summary>
    [CliOption("--input-file-list")]
    public string? InputFileList { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the command skips a file that already has a signature.
    /// </summary>
    [CliFlag("--skip-signed")]
    public bool? SkipSigned { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the command appends the signature to the existing signatures of a file.
    /// </summary>
    [CliFlag("--append-signature")]
    public bool? AppendSignature { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the signature includes page hashes.
    /// </summary>
    [CliFlag("--page-hashing")]
    public bool? PageHashing { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the signature excludes page hashes.
    /// </summary>
    [CliFlag("--no-page-hashing")]
    public bool? NoPageHashing { get; init; }

    /// <summary>
    ///     Gets or initializes the number of files the command signs at the same time.
    /// </summary>
    [CliOption("--max-degree-of-parallelism")]
    public int? MaxDegreeOfParallelism { get; init; }

    /// <summary>
    ///     Gets or initializes the paths of the files to sign.
    /// </summary>
    [CliArgument]
    public string[]? Files { get; init; }
}
