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

using System.Drawing;
using System.IO;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Inspection.Previews;
using Color = System.Drawing.Color;

namespace RevitLookup.Descriptors.Tests.Inspection;

internal sealed class RevitImagesTests
{
    [Test]
    [Arguments(4000, 3000, 552, 316, 421, 316)]
    [Arguments(4000, 1000, 552, 316, 552, 138)]
    [Arguments(32, 32, 552, 316, 32, 32)]
    [Arguments(4000, 1, 552, 316, 552, 1)]
    public async Task CreatePreview_Image_HasItsProportionsInTheLimits(int width, int height, int maxWidth, int maxHeight, int expectedWidth, int expectedHeight)
    {
        // Arrange
        using var image = new Bitmap(width, height);
        image.SetPixel(0, 0, Color.Red);

        // Act
        var preview = RevitImages.CreatePreview(image, maxWidth, maxHeight);

        // Assert
        using var result = new Bitmap(new MemoryStream(preview.Content));
        using (Assert.Multiple())
        {
            await Assert.That(preview.MediaType).IsEqualTo("image/png");
            await Assert.That((result.Width, result.Height)).IsEqualTo((expectedWidth, expectedHeight));
        }
    }

    [Test]
    public async Task CreatePreview_WithoutLimits_ReturnsTheSamePixels()
    {
        // Arrange
        using var image = new Bitmap(3, 2);
        image.SetPixel(2, 1, Color.FromArgb(128, 255, 128, 0));

        // Act
        var preview = RevitImages.CreatePreview(image, maxWidth: null, maxHeight: null);

        // Assert
        using var result = new Bitmap(new MemoryStream(preview.Content));
        using (Assert.Multiple())
        {
            await Assert.That(RevitImages.GetSize(image)).IsEqualTo((3, 2));
            await Assert.That(result.GetPixel(2, 1)).IsEqualTo(Color.FromArgb(128, 255, 128, 0));
        }
    }
}
