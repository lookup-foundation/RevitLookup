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

namespace RevitLookup.ServiceDefaults;

/// <summary>
///     Contains the environment that the build compiles into the add-in and the programs.
/// </summary>
/// <remarks>The <c>Environment</c> property of MSBuild selects it, and only the release pipeline sets this property.</remarks>
public static class BuildEnvironment
{
    /// <summary>
    ///     The name of the environment of a release.
    /// </summary>
    internal const string Production = "Production";

    /// <summary>
    ///     Gets the name of the environment.
    /// </summary>
    /// <value><c>Production</c> for a release and <c>Development</c> for every other build.</value>
#if ENVIRONMENT_PRODUCTION
    public static string Name => Production;
#else
    public static string Name => "Development";
#endif

    /// <summary>
    ///     Gets a value indicating whether the build is a release.
    /// </summary>
    /// <remarks>The configuration of a release contains no environment variables.</remarks>
    public static bool IsProduction => Name == Production;
}
