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

using RevitLookup.ServiceDefaults.Telemetry;

namespace RevitLookup.Playground.GitHub;

/// <summary>
///     Contains the entry point of the emulated GitHub in a separate process.
/// </summary>
internal static class Program
{
    /// <summary>
    ///     Starts the server.
    /// </summary>
    /// <param name="args">The arguments of the command line.</param>
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.AddTelemetry();

        await using var application = GitHubApplication.Build(builder);
        await application.RunAsync();
    }
}
