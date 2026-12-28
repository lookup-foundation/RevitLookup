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

using Avalonia.Controls;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Tests.Geometry;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Settings.Geometry;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ShapePageTests
{
    [Test]
    [Arguments("Face", ShapeKind.Face)]
    [Arguments("Mesh", ShapeKind.Mesh)]
    [Arguments("Solid", ShapeKind.Solid)]
    [Arguments("Curve", ShapeKind.Curve)]
    [Arguments("Curve loop", ShapeKind.CurveLoop)]
    [Arguments("Point", ShapeKind.Point)]
    public async Task Size_Slider_ChangesOnlyPreview(string name, ShapeKind kind, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var options = desktop.GetOptions(kind);
        var sample = options.Sample;
        window.OpenPage(name);
        var preview = window.FindVisible<ShapeDrawing>().Single();
        var picture = preview.Picture;

        // Act
        var slider = window.FindVisible<Slider>().Last();
        slider.Value = slider.Maximum;
        var isLayoutValid = preview is { IsMeasureValid: true, IsArrangeValid: true };

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(preview.Picture).IsNotSameReferenceAs(picture);
            await Assert.That(isLayoutValid).IsTrue();
            await Assert.That(options.Sample).IsSameReferenceAs(sample);
        }

        // Act
        window.OpenPage("Geometry");

        // Assert
        await Assert.That(window.FindVisible<ShapeDrawing>().Select(static drawing => drawing.Picture)).Contains(sample);
    }
}
