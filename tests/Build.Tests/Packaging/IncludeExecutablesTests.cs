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

using Build.Pipeline.Packaging;
using ModularPipelines.FileSystem;

namespace Build.Tests.Packaging;

internal sealed class IncludeExecutablesTests
{
    [Test]
    public async Task Copy_PublishedExecutable_CopiesFilesWithoutSymbols(CancellationToken cancellationToken)
    {
        // Arrange
        var directory = Directory.CreateTempSubdirectory("Build.Tests");
        var source = directory.CreateSubdirectory("native");
        var destination = Path.Combine(directory.FullName, "Desktop");
        await File.WriteAllTextAsync(Path.Combine(source.FullName, "RevitLookup.Desktop.exe"), "executable", cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(source.FullName, "RevitLookup.Desktop.pdb"), "symbols", cancellationToken);

        // Act
        string[] files;
        try
        {
            await IncludeExecutablesModule.CopyAsync(new FolderPath(source.FullName), new FolderPath(destination), cancellationToken);
            files = [.. new DirectoryInfo(destination).EnumerateFiles().Select(file => file.Name)];
        }
        finally
        {
            directory.Delete(recursive: true);
        }

        // Assert
        await Assert.That(files).IsEquivalentTo(["RevitLookup.Desktop.exe"]);
    }

    [Test]
    public async Task Copy_DestinationWithFilesOfAnotherBuild_Throws(CancellationToken cancellationToken)
    {
        // Arrange
        var directory = Directory.CreateTempSubdirectory("Build.Tests");
        var source = directory.CreateSubdirectory("native");
        var destination = directory.CreateSubdirectory("Desktop");
        await File.WriteAllTextAsync(Path.Combine(source.FullName, "RevitLookup.Desktop.exe"), "executable", cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(destination.FullName, "RevitLookup.Desktop.dll"), "assembly", cancellationToken);

        // Act
        async Task CopyAsync() => await IncludeExecutablesModule.CopyAsync(new FolderPath(source.FullName), new FolderPath(destination.FullName), cancellationToken);

        // Assert
        try
        {
            await Assert.That(CopyAsync).Throws<InvalidOperationException>().WithMessageContaining("contains files of another build");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
