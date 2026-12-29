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

using Microsoft.AspNetCore.Http.HttpResults;

namespace RevitLookup.Playground.GitHub.Settings;

/// <summary>
///     Contains extension members for <see cref="IEndpointRouteBuilder" /> to control the emulated GitHub.
/// </summary>
/// <remarks>The real GitHub doesn't have this route.</remarks>
internal static partial class GitHubSettingsEndpoints
{
    /// <summary>
    ///     The path of the settings.
    /// </summary>
    public const string Path = "/emulator/settings";

    /// <summary>
    ///     Defines extensions for <see cref="IEndpointRouteBuilder" />.
    /// </summary>
    /// <param name="builder">The <see cref="IEndpointRouteBuilder" /> to add the routes to.</param>
    extension(IEndpointRouteBuilder builder)
    {
        /// <summary>
        ///     Maps the routes that read and replace the settings.
        /// </summary>
        public void MapSettings()
        {
            builder.MapGet(Path, ReadSettings);
            builder.MapPut(Path, ReplaceSettings);
        }
    }

    private static Ok<GitHubSettings> ReadSettings(GitHubSettingsStore store)
    {
        return TypedResults.Ok(store.Current);
    }

    private static NoContent ReplaceSettings(GitHubSettings settings, GitHubSettingsStore store, ILogger<GitHubSettingsStore> logger)
    {
        store.Current = settings;
        LogReplaced(logger, settings);

        return TypedResults.NoContent();
    }

    [LoggerMessage(LogLevel.Information, "The settings of the server are {Settings}")]
    private static partial void LogReplaced(ILogger logger, GitHubSettings settings);
}
