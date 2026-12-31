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

namespace RevitLookup.ServiceDefaults.Tests;

internal sealed class AtomicFileTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup.Tests.");

    [Test]
    public async Task Replace_FailedWrite_PreservesPreviousContent(CancellationToken cancellationToken)
    {
        // Arrange
        var path = Path.Combine(_folder.FullName, "General.json");
        await File.WriteAllTextAsync(path, "Previous", cancellationToken);

        // Act
        await Assert.That(() => AtomicFile.Replace(path, static temporaryPath =>
        {
            File.WriteAllText(temporaryPath, "Incomplete");
            throw new IOException("The disk is full.");
        })).Throws<IOException>();

        // Assert
        await Assert.That(await File.ReadAllTextAsync(path, cancellationToken)).IsEqualTo("Previous");
        await Assert.That(_folder.GetFiles()).HasSingleItem().Because("the temporary file is deleted");
    }

    public void Dispose()
    {
        _folder.Delete(recursive: true);
    }
}
