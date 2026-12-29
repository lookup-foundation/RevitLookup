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

using System.Buffers.Binary;
using RevitLookup.Playground.Revit.Model;

namespace RevitLookup.Playground.Revit.Tests.Model;

internal sealed class SampleImageTests
{
    [Test]
    [Arguments(4000, 3000, 421, 316)]
    [Arguments(4000, 1000, 552, 138)]
    [Arguments(4000, 1, 552, 1)]
    [Arguments(32, 32, 32, 32)]
    public async Task CreatePreview_Image_HasItsProportionsInTheLimits(int width, int height, int expectedWidth, int expectedHeight)
    {
        // Arrange
        var image = new SampleImage("System.Drawing.Bitmap", width, height);

        // Act
        var content = image.CreatePreview(maxWidth: 552, maxHeight: 316).Content;

        // Assert
        // The chunk with the size follows the signature of 8 bytes, its length, and its name
        var size = (BinaryPrimitives.ReadInt32BigEndian(content.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(content.AsSpan(20)));
        await Assert.That(size).IsEqualTo((expectedWidth, expectedHeight));
    }
}
