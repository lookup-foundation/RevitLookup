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
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Settings;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Geometry.Options;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ShapeOptionsViewTests
{
    [Test]
    public async Task Shade_Click_ChangesSettingOfPart(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage("Solid");
        var shades = window.FindVisible<ColorPicker>().First().FindVisible<DropDownButton>().Single().FindVisible<Button>().ToArray();
        var expectedCode = (string?)ToolTip.GetTip(shades[^1]);

        // Act
        window.Click(shades[^1]);

        // Assert
        await Assert.That(shades).Count().IsEqualTo(4);
        await Assert.That(desktop.GetOptions(ShapeKind.Solid).Style.Parts![0].Color).IsEqualTo(expectedCode);
    }
}
