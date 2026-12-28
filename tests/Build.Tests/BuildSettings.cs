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

namespace Build.Tests;

/// <summary>
///     Provides the options from the <c>appsettings.json</c> file of the build pipeline.
/// </summary>
internal static class BuildSettings
{
    /// <summary>
    ///     Reads the specified section of the file.
    /// </summary>
    public static TOptions Read<TOptions>(string sectionName) where TOptions : class
    {
        return new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"))
            .Build()
            .GetRequiredSection(sectionName)
            .Get<TOptions>()!;
    }
}
