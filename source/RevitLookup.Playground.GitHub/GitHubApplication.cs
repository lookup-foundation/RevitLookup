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

using Microsoft.Extensions.DependencyInjection.Extensions;
using RevitLookup.Playground.GitHub.Releases;
using RevitLookup.Playground.GitHub.Settings;

namespace RevitLookup.Playground.GitHub;

/// <summary>
///     Composes the emulated GitHub, which runs in its own process or in the process of the emulated Revit.
/// </summary>
internal static class GitHubApplication
{
    /// <summary>
    ///     The path that answers when the server is ready.
    /// </summary>
    /// <remarks>The real GitHub doesn't have this route. The delay and the error of the settings don't change its answer.</remarks>
    private const string HealthPath = "/health";

    /// <summary>
    ///     Builds the server.
    /// </summary>
    /// <param name="builder">The builder with the address and the log of the server.</param>
    /// <returns>The server before its start.</returns>
    public static WebApplication Build(WebApplicationBuilder builder)
    {
        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<GitHubSettingsStore>();
        builder.Services.AddHealthChecks();
        builder.Services.ConfigureHttpJsonOptions(static options => options.SerializerOptions.TypeInfoResolverChain.Insert(0, GitHubSettingsJsonContext.Default));

        var application = builder.Build();

        application.MapReleases();
        application.MapSettings();
        application.MapHealthChecks(HealthPath);

        return application;
    }
}
