using System.ComponentModel.DataAnnotations;
using ModularPipelines.Secrets;

namespace Build.Pipeline.Publishing;

/// <summary>
///     Represents the options of the release that the pipeline publishes.
/// </summary>
[UsedImplicitly(ImplicitUseKindFlags.Assign, ImplicitUseTargetFlags.Members)]
public sealed class PublishOptions
{
    /// <summary>
    ///     The name of the configuration section that contains the options.
    /// </summary>
    public const string ConfigurationSectionName = "Publish";

    /// <summary>
    ///     Gets or sets the version of the release, equal to the name of its Git tag.
    /// </summary>
    /// <remarks>If the value is empty, GitVersion calculates the version from the Git history.</remarks>
    /// <example><c>2027.0.4</c> or <c>2027.1.0-preview.1</c>.</example>
    [Required]
    public string? Version { get; set; }

    /// <summary>
    ///     Gets or sets the path to the changelog file that contains the release notes.
    /// </summary>
    /// <value>A path relative to the repository root.</value>
    [Required]
    public string ChangelogFile { get; set; } = null!;

    /// <summary>
    ///     Gets or sets the GitHub token that submits the packages to the WinGet community repository.
    /// </summary>
    /// <remarks>If the value is empty, the pipeline submits no package.</remarks>
    [SecretValue]
    public string? WinGetToken { get; set; }
}
