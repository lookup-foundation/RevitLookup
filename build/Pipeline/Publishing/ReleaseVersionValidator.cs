using Microsoft.Extensions.Options;

namespace Build.Pipeline.Publishing;

/// <summary>
///     Validates that the version of the release is the version of the add-in for one of the supported versions of Revit.
/// </summary>
/// <param name="buildOptions">The options that list the versions of the add-in.</param>
/// <remarks>The version of a prerelease matches a version of the add-in with the same label or without a label.</remarks>
internal sealed class ReleaseVersionValidator(IOptions<BuildOptions> buildOptions) : IValidateOptions<PublishOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, PublishOptions options)
    {
        if (string.IsNullOrEmpty(options.Version))
        {
            return ValidateOptionsResult.Skip;
        }

        var versions = buildOptions.Value.Versions.Values;
        if (versions.Contains(options.Version) || versions.Contains(options.Version.Split('-')[0]))
        {
            return ValidateOptionsResult.Success;
        }

        return ValidateOptionsResult.Fail($"Cannot publish the release '{options.Version}'. The section '{BuildOptions.ConfigurationSectionName}:{nameof(BuildOptions.Versions)}' of build/appsettings.json has no such version. Change the versions in the commit of the release, and then create the tag.");
    }
}
