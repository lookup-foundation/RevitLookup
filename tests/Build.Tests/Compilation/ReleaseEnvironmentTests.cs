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

using Build.Pipeline.Compilation.Executables;
using Build.Pipeline.Compilation.Revit;
using Build.Pipeline.Versioning;
using ModularPipelines.FileSystem;

namespace Build.Tests.Compilation;

internal sealed class ReleaseEnvironmentTests
{
    private static readonly AddinVersion Addin = new() { Configuration = "Release.R27", RevitVersion = 2027, Version = "2027.0.4" };

    [Test]
    public async Task CreateOptions_Executable_CompilesProduction()
    {
        // Arrange
        var versioning = new ResolveVersioningResult { Version = "2027.0.4", PreviousVersion = null, Addins = [Addin] };

        // Act
        var options = PublishNativeExecutablesModule.CreateOptions(new FilePath("RevitLookup.Desktop.csproj"), new FolderPath("native"), versioning);

        // Assert
        await Assert.That(options.Properties!).Contains(("Environment", "Production"));
    }

    [Test]
    public async Task CreateOptions_Addin_CompilesProduction()
    {
        // Act
        var options = PublishAddinModule.CreateOptions(new FilePath("RevitLookup.csproj"), Addin);

        // Assert
        await Assert.That(options.Properties!).Contains(("Environment", "Production"));
    }
}
