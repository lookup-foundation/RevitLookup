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

using Microsoft.Extensions.Configuration;
using ModularPipelines;

namespace Build.Tests;

/// <summary>
///     Creates the pipelines that the tests run in the test process.
/// </summary>
internal static class TestPipeline
{
    /// <summary>
    ///     Creates a pipeline builder with the <c>appsettings.json</c> file of the build pipeline.
    /// </summary>
    /// <param name="recorder">The replacement for the command line.</param>
    /// <param name="settings">The settings that override the file.</param>
    /// <returns>The builder without modules.</returns>
    /// <remarks>The pipelines of parallel tests write no report, because the path of the report is the same for every pipeline.</remarks>
    public static PipelineBuilder CreateBuilder(CommandRecorder recorder, Dictionary<string, string?> settings)
    {
        var builder = ModularPipelines.Pipeline.CreateBuilder();
        builder.Configuration.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"));
        builder.Configuration.AddInMemoryCollection(settings);
        builder.ConfigureOptions(options => options with { RunReport = options.RunReport with { AutoWriteInCi = false, HistoryRetention = 0 } });
        builder.AddCommandInterceptor(recorder);

        return builder;
    }
}
