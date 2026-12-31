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
        foreach (var addin in AddinVersion.CreateAll(options.Versions.Keys, options.Versions))
        {
            if (!MsiVersion.TryParse(addin.Version, out var productVersion) || productVersion.Major != addin.RevitVersion % 100)
            {
                failures.AddError($"The value '{addin.Version}' of '{BuildOptions.ConfigurationSectionName}:{nameof(BuildOptions.Versions)}:{addin.Configuration}' is not a version for Revit {addin.RevitVersion}. Use a version in the form '{addin.RevitVersion}.0.4'.");
            }
        }

        return failures.Build();
    }
}
