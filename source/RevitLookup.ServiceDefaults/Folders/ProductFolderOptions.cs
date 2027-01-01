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

namespace RevitLookup.ServiceDefaults.Folders;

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
    ///     The name of the folder of a development build.
    /// </summary>
    internal const string DevelopmentName = "RevitLookup.Playground";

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
    ///     Gets or initializes the path of the settings, which move with the user to another computer.
    /// </summary>
    /// <value>The default value contains the name of the folder, for example <c>%AppData%\LookupFoundation\RevitLookup</c>.</value>
    public string RoamingDataPath
    {
        get => field ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), CompanyFolderName, Name);
        init;
    }

    /// <summary>
    ///     Gets or initializes the path of the logs, which remain on this computer.
    /// </summary>
    /// <value>The default value contains the name of the folder, for example <c>%LocalAppData%\LookupFoundation\RevitLookup</c>.</value>
    public string LocalDataPath
    {
        get => field ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), CompanyFolderName, Name);
        init;
    }

    /// <summary>
    ///     Gets the path of the log files.
    /// </summary>
    public string LogPath => Path.Combine(LocalDataPath, "Logs");

    /// <summary>
    ///     Reads the options in a process without a host.
    /// </summary>
    /// <param name="environmentName">The name of the environment from <see cref="BuildEnvironment.Name" />.</param>
    /// <returns>The options with the name from <see cref="NameVariable" />, or with the name from <see cref="GetName" /> if the variable has no value or the environment is <c>Production</c>.</returns>
    public static ProductFolderOptions FromEnvironment(string environmentName)
    {
        var name = environmentName == BuildEnvironment.Production ? null : Environment.GetEnvironmentVariable(NameVariable);

        return new ProductFolderOptions { Name = name ?? GetName(environmentName) };
    }

    /// <summary>
    ///     Gets the path of the settings of one version of Revit.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <returns>The path of the folder.</returns>
    public string GetSettingsPath(string revitVersion)
    {
        return Path.Combine(RoamingDataPath, revitVersion, "Settings");
    }

    /// <summary>
    ///     Gets the name of the folder in an environment without a configured name.
    /// </summary>
    /// <param name="environmentName">The name of the environment from <see cref="BuildEnvironment.Name" />.</param>
    /// <returns><see cref="DefaultName" /> for <c>Production</c> and <see cref="DevelopmentName" /> for every other environment.</returns>
    internal static string GetName(string environmentName)
    {
        return environmentName == BuildEnvironment.Production ? DefaultName : DevelopmentName;
    }
}
