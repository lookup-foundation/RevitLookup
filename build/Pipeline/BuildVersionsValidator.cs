using Build.Pipeline.Versioning;
using Installer.Msi.Abstractions.WindowsInstaller;
using Microsoft.Extensions.Options;

namespace Build.Pipeline;

/// <summary>
///     Validates that the major number of each version is the version of Revit that its configuration compiles for.
/// </summary>
internal sealed class BuildVersionsValidator : IValidateOptions<BuildOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, BuildOptions options)
    {
        var failures = new ValidateOptionsResultBuilder();
        foreach (var (configuration, version) in options.Versions)
        {
            var section = $"{BuildOptions.ConfigurationSectionName}:{nameof(BuildOptions.Versions)}:{configuration}";
            if (!RevitConfiguration.TryGetRevitVersion(configuration, out var revitVersion))
            {
                failures.AddError($"The key '{section}' does not name a version of Revit. Use the name of a solution configuration, for example, 'Release.R27'.");
                continue;
            }

            if (!MsiVersion.TryParse(version, out var productVersion) || productVersion.Major != revitVersion % 100)
            {
                failures.AddError($"The value '{version}' of '{section}' is not a version for Revit {revitVersion}. Use a version in the form '{revitVersion}.0.4'.");
            }
        }

        return failures.Build();
    }
}
