using System.ComponentModel.DataAnnotations;
using ModularPipelines.Secrets;

namespace Build.Pipeline.Publishing.NuGet;

/// <summary>
///     Represents the options of the NuGet feed of the organization.
/// </summary>
/// <remarks>Only the <c>publish</c> stage validates the options.</remarks>
[UsedImplicitly(ImplicitUseKindFlags.Assign, ImplicitUseTargetFlags.Members)]
public sealed class NuGetOptions
{
    /// <summary>
    ///     The name of the configuration section that contains the options.
    /// </summary>
    public const string ConfigurationSectionName = "NuGet";

    /// <summary>
    ///     Gets or sets the URL of the NuGet feed.
    /// </summary>
    /// <example><c>https://nuget.pkg.github.com/lookup-foundation/index.json</c>.</example>
    [Required]
    [Url]
    public string Source { get; set; } = null!;

    /// <summary>
    ///     Gets or sets the token that pushes the packages to the feed.
    /// </summary>
    [Required]
    [SecretValue]
    public string ApiKey { get; set; } = null!;
}
