using Microsoft.Extensions.Options;

namespace Build.Pipeline.Publishing;

/// <summary>
///     Validates the options of the release that the pipeline publishes.
/// </summary>
[OptionsValidator]
internal sealed partial class PublishOptionsValidator : IValidateOptions<PublishOptions>;
