using Microsoft.Extensions.Options;

namespace Build.Pipeline.Signing.Vault;

/// <summary>
///     Validates the Azure Key Vault and the certificate that sign the released files.
/// </summary>
[OptionsValidator]
internal sealed partial class SigningOptionsValidator : IValidateOptions<SigningOptions>;
