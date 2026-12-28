using System.ComponentModel.DataAnnotations;

namespace Build.Pipeline.Packaging;

/// <summary>
///     Represents the vendor details of the Autodesk bundle.
/// </summary>
/// <seealso href="https://www.autodesk.com/autodesk-university/class/AppBundle-Cross-Distribution-Autodesk-Products-App-Store-and-Forge-2020">AppBundle: Cross-Distribution Autodesk Products, App Store, and Forge</seealso>
[UsedImplicitly(ImplicitUseKindFlags.Assign, ImplicitUseTargetFlags.Members)]
public sealed class BundleOptions
{
    /// <summary>
    ///     The name of the configuration section that contains the options.
    /// </summary>
    public const string ConfigurationSectionName = "Bundle";

    /// <summary>
    ///     Gets or sets the name of the vendor.
    /// </summary>
    [Required]
    public string VendorName { get; set; } = null!;

    /// <summary>
    ///     Gets or sets the address of the website of the vendor.
    /// </summary>
    [Url]
    [Required]
    public string VendorUrl { get; set; } = null!;

    /// <summary>
    ///     Gets or sets the email address of the vendor.
    /// </summary>
    /// <value>Defaults to an empty string.</value>
    public string VendorEmail { get; set; } = string.Empty;
}
