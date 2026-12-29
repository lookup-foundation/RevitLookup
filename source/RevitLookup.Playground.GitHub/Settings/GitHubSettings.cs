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

using System.Text.Json.Serialization;

namespace RevitLookup.Playground.GitHub.Settings;

/// <summary>
///     Represents the releases and the errors that a developer selects for the emulated GitHub.
/// </summary>
internal sealed record GitHubSettings
{
    /// <summary>
    ///     Gets or initializes a value indicating whether <see cref="Releases.ReleaseCatalog.NewVersion" /> is published.
    /// </summary>
    public bool HasNewVersion { get; init; }

    /// <summary>
    ///     Gets or initializes the time before a response and the time of a complete download.
    /// </summary>
    public TimeSpan Delay { get; init; }

    /// <summary>
    ///     Gets or initializes the error of the responses.
    /// </summary>
    public ResponseError Error { get; init; }
}

/// <summary>
///     Contains the generated metadata of the settings.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
[JsonSerializable(typeof(GitHubSettings))]
internal sealed partial class GitHubSettingsJsonContext : JsonSerializerContext;
