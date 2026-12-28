using Microsoft.Extensions.Options;

namespace Build.Pipeline.Packaging;

/// <summary>
///     Validates the vendor details of the Autodesk bundle.
/// </summary>
[OptionsValidator]
internal sealed partial class BundleOptionsValidator : IValidateOptions<BundleOptions>;
