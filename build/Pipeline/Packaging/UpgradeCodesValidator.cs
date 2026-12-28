using Microsoft.Extensions.Options;

namespace Build.Pipeline.Packaging;

/// <summary>
///     Validates that each configuration with a version has a unique upgrade code.
/// </summary>
/// <param name="buildOptions">The options that list the versions of the add-in.</param>
internal sealed class UpgradeCodesValidator(IOptions<BuildOptions> buildOptions) : IValidateOptions<InstallerOptions>
{
    private const string Section = $"{InstallerOptions.ConfigurationSectionName}:{nameof(InstallerOptions.UpgradeCodes)}";

    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, InstallerOptions options)
    {
        var failures = new ValidateOptionsResultBuilder();
        foreach (var configuration in buildOptions.Value.Versions.Keys)
        {
            if (options.UpgradeCodes.GetValueOrDefault(configuration) == Guid.Empty)
            {
                failures.AddError($"The section '{Section}' has no upgrade code for '{configuration}'. Create a GUID for a new version of Revit, and never change it after the first release.");
            }
        }

        foreach (var duplicates in options.UpgradeCodes.GroupBy(upgradeCode => upgradeCode.Value).Where(group => group.Count() > 1))
        {
            failures.AddError($"The section '{Section}' has the upgrade code '{duplicates.Key}' for {string.Join(" and ", duplicates.Select(upgradeCode => $"'{upgradeCode.Key}'"))}. An installer with this code removes the add-in of the other version of Revit. Use a separate code for each configuration.");
        }

        return failures.Build();
    }
}
