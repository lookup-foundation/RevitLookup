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

namespace RevitLookup.Contracts.Updates.Releases;

/// <summary>
///     Represents the server with the releases of RevitLookup.
/// </summary>
internal sealed class GitHubOptions
{
    /// <summary>
    ///     The name of the section in the configuration.
    /// </summary>
    public const string ConfigurationSectionName = "GitHub";

    /// <summary>
    ///     The address of GitHub.
    /// </summary>
    public const string DefaultAddress = "https://api.github.com/";

    /// <summary>
    ///     The environment variable with the address of the server.
    /// </summary>
    /// <remarks>A release ignores this variable.</remarks>
    public const string AddressVariable = $"{ConfigurationSectionName}__{nameof(Address)}";

    /// <summary>
    ///     Gets or sets the address before the path of a request.
    /// </summary>
    /// <value>The default value is <see cref="DefaultAddress" />.</value>
    public Uri Address { get; set; } = new(DefaultAddress);

    /// <summary>
    ///     Reads the options in a process without a host.
    /// </summary>
    /// <param name="environmentName">The name of the environment from <see cref="BuildEnvironment.Name" />.</param>
    /// <returns>The options with the address from <see cref="AddressVariable" />, or with <see cref="DefaultAddress" /> if the variable has no value or the environment is <c>Production</c>.</returns>
    public static GitHubOptions FromEnvironment(string environmentName)
    {
        var address = environmentName == "Production" ? null : Environment.GetEnvironmentVariable(AddressVariable);

        return new GitHubOptions { Address = new Uri(address ?? DefaultAddress) };
    }
}
