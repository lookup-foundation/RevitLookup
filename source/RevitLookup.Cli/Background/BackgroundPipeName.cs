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

using RevitLookup.Contracts.Background;
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Cli.Background;

/// <summary>
///     Defines the name of the pipe of the background process for the product folder of this build.
/// </summary>
internal static class BackgroundPipeName
{
    /// <summary>
    ///     Creates the name of the pipe.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <returns>The name of the pipe.</returns>
    public static string Create(string revitVersion)
    {
        return BackgroundPipe.CreateName(revitVersion, ProductFolderOptions.FromEnvironment(BuildEnvironment.Name).Name);
    }
}
