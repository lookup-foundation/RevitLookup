using System.ComponentModel.DataAnnotations;
using ModularPipelines.Secrets;

namespace Build.Pipeline.Signing.Vault;

/// <summary>
///     Represents the Azure Key Vault and the certificate that sign the released files.
/// </summary>
[UsedImplicitly(ImplicitUseKindFlags.Assign, ImplicitUseTargetFlags.Members)]
public sealed class SigningOptions
{
    /// <summary>
    ///     The name of the configuration section that contains the options.
    /// </summary>
    public const string ConfigurationSectionName = "Signing";

    /// <summary>
    ///     Gets or sets the URI of the Azure Key Vault that stores the certificate.
    /// </summary>
    [Required]
    [Url]
    public string VaultUri { get; set; } = null!;

    /// <summary>
    ///     Gets or sets the identifier of the Microsoft Entra tenant of the vault.
    /// </summary>
    [Required]
    public string TenantId { get; set; } = null!;

    /// <summary>
    ///     Gets or sets the client identifier of the application that reads the vault.
    /// </summary>
    [Required]
    public string ClientId { get; set; } = null!;

    /// <summary>
    ///     Gets or sets the client secret of the application that reads the vault.
    /// </summary>
    [Required]
    [SecretValue]
    public string ClientSecret { get; set; } = null!;

    /// <summary>
    ///     Gets or sets the name of the certificate in the vault.
    /// </summary>
    [Required]
    public string CertificateName { get; set; } = null!;
}
