using System.ComponentModel.DataAnnotations;

namespace Build.Pipeline;

/// <summary>
///     Represents the options that the steps of the build pipeline share.
/// </summary>
[UsedImplicitly(ImplicitUseKindFlags.Assign, ImplicitUseTargetFlags.Members)]
public sealed class BuildOptions
{
    /// <summary>
    ///     The name of the configuration section that contains the options.
    /// </summary>
    public const string ConfigurationSectionName = "Build";

    /// <summary>
    ///     Gets or sets the versions of RevitLookup keyed by the name of the solution configuration.
    /// </summary>
    /// <example>The key <c>Release.R27</c> has the value <c>2027.0.4</c>.</example>
    [MinLength(1)]
    public Dictionary<string, string> Versions { get; set; } = [];

    /// <summary>
    ///     Gets or sets the path to the output directory of the installers and the bundle.
    /// </summary>
    /// <value>A path relative to the repository root.</value>
    [Required]
    public string OutputDirectory { get; set; } = null!;
}
