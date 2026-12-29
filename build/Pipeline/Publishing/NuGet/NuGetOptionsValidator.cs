using Microsoft.Extensions.Options;

namespace Build.Pipeline.Publishing.NuGet;

/// <summary>
///     Validates the options of the NuGet feed of the organization.
/// </summary>
[OptionsValidator]
internal sealed partial class NuGetOptionsValidator : IValidateOptions<NuGetOptions>;
