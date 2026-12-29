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
using RevitLookup.Contracts.Folders;

namespace RevitLookup.Contracts.Tests.Background;

internal sealed class BackgroundPipeTests
{
    [Test]
    public async Task CreateName_ProductFolders_ReturnsSeparateNames()
    {
        // Act
        var installedName = BackgroundPipe.CreateName("2027", ProductFolderOptions.DefaultName);
        var playgroundName = BackgroundPipe.CreateName("2027", "RevitLookup.Playground");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(installedName).StartsWith("RevitLookup.2027.").And.DoesNotContain("Playground");
            await Assert.That(playgroundName).IsEqualTo($"{installedName}.RevitLookup.Playground");
        }
    }

    [Test]
    [NotInParallel(ProductFolderOptions.NameVariable)]
    public async Task CreateName_WithoutVariable_ReturnsNameOfInstalledProduct()
    {
        await Assert.That(BackgroundPipe.CreateName("2027")).IsEqualTo(BackgroundPipe.CreateName("2027", ProductFolderOptions.DefaultName));
    }
}
