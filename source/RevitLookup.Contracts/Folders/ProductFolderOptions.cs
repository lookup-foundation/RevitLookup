// Copyright (c) Lookup Foundation and Contributors
// 
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
// 
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace RevitLookup.Contracts.Folders;

/// <summary>
///     Represents the folder of the settings and the logs of the product.
/// </summary>
public sealed class ProductFolderOptions
{
    /// <summary>
    ///     The name of the section in the configuration.
    /// </summary>
    public const string ConfigurationSectionName = "ProductFolder";

    /// <summary>
    ///     The name of the folder of the company, which contains the folder of each product.
    /// </summary>
    public const string CompanyFolderName = "LookupFoundation";

    /// <summary>
    ///     The name of the folder of an installed RevitLookup.
    /// </summary>
    public const string DefaultName = "RevitLookup";

    /// <summary>
    ///     The environment variable with the name of the folder.
    /// </summary>
    /// <remarks>A release ignores this variable.</remarks>
    public const string NameVariable = $"{ConfigurationSectionName}__{nameof(Name)}";

    /// <summary>
    ///     Gets or sets the name of the folder in the folder of the company.
    /// </summary>
    /// <value>The default value is <see cref="DefaultName" />.</value>
    [Required]
    [RegularExpression("^[A-Za-z0-9][A-Za-z0-9._-]*$", ErrorMessage = "The field {0} must be the name of a folder with letters, digits, periods, hyphens, and underscores.")]
    public string Name { get; set; } = DefaultName;

    /// <summary>
    ///     Gets the path of the settings, which move with the user to another computer.
    /// </summary>
    /// <example><c>%AppData%\LookupFoundation\RevitLookup</c>.</example>
    public string RoamingDataPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), CompanyFolderName, Name);

    /// <summary>
    ///     Gets the path of the logs, which belong to this computer.
    /// </summary>
    /// <example><c>%LocalAppData%\LookupFoundation\RevitLookup</c>.</example>
    public string LocalDataPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), CompanyFolderName, Name);

    /// <summary>
    ///     Reads the options in a process without a host.
    /// </summary>
    /// <param name="configuration">The configuration with the section of the options.</param>
    /// <returns>The options with the configured name, or with <see cref="DefaultName" /> if the configuration has no name.</returns>
    public static ProductFolderOptions FromConfiguration(IConfiguration configuration)
    {
        return new ProductFolderOptions { Name = configuration[ConfigurationPath.Combine(ConfigurationSectionName, nameof(Name))] ?? DefaultName };
    }
}
