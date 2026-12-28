namespace Build.Pipeline.Packaging;

/// <summary>
///     Represents the options of the installer packages.
/// </summary>
[UsedImplicitly(ImplicitUseKindFlags.Assign, ImplicitUseTargetFlags.Members)]
public sealed class InstallerOptions
{
    /// <summary>
    ///     The name of the configuration section that contains the options.
    /// </summary>
    public const string ConfigurationSectionName = "Installer";

    /// <summary>
    ///     Gets or sets the upgrade codes keyed by the name of the solution configuration.
    /// </summary>
    /// <remarks>
    ///     If a release has the upgrade code of the installed product, the release upgrades the installed product.
    ///     If the upgrade code differs, the release is installed side by side with the installed product.
    /// </remarks>
    public Dictionary<string, Guid> UpgradeCodes { get; set; } = [];
}
