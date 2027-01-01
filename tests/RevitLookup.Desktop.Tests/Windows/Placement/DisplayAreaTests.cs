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

using Avalonia;
using RevitLookup.Desktop.Windows.Placement;

namespace RevitLookup.Desktop.Tests.Windows.Placement;

internal sealed class DisplayAreaTests
{
    private static readonly DisplayArea Primary = new(new PixelRect(0, 0, 1920, 1040), Scaling: 1);
    private static readonly DisplayArea Left = new(new PixelRect(-3840, 0, 3840, 2100), Scaling: 2);

    [Test]
    public async Task Constrain_PlaceOnConnectedDisplay_PreservesPlace()
    {
        // Arrange
        var placement = new WindowPlacement { X = -3000, Y = 200, Width = 1000, Height = 700 };

        // Act
        var result = DisplayArea.Constrain(placement, [Primary, Left], fallbackCenter: Primary.Bounds.Center);

        // Assert
        await Assert.That(result).IsEqualTo(placement);
    }

    [Test]
    public async Task Constrain_PlaceOnDisconnectedDisplay_UsesCenterOfSelectedDisplay()
    {
        // Arrange
        var placement = new WindowPlacement { X = 4000, Y = 200, Width = 1000, Height = 700, IsMaximized = true };

        // Act
        var result = DisplayArea.Constrain(placement, [Primary, Left], fallbackCenter: Left.Bounds.Center);

        // Assert
        await Assert.That(result).IsEqualTo(placement with { X = -3840 + (3840 - 2000) / 2, Y = (2100 - 1400) / 2 });
    }

    [Test]
    public async Task Constrain_NoSelectedDisplay_UsesCenterOfPrimaryDisplay()
    {
        // Act
        var result = DisplayArea.Constrain(new WindowPlacement(), [Primary, Left], fallbackCenter: null);

        // Assert
        await Assert.That(result).IsEqualTo(new WindowPlacement { X = (1920 - 1400) / 2, Y = (1040 - 860) / 2 });
    }

    [Test]
    public async Task Constrain_WindowBeyondEdge_MovesWindowInsideDisplay()
    {
        // Arrange
        var placement = new WindowPlacement { X = 1200, Y = 600, Width = 1000, Height = 700 };

        // Act
        var result = DisplayArea.Constrain(placement, [Primary], fallbackCenter: null);

        // Assert
        await Assert.That(result).IsEqualTo(placement with { X = 920, Y = 340 });
    }

    [Test]
    public async Task Constrain_WindowLargerThanDisplay_TakesSizeOfDisplay()
    {
        // Arrange
        var placement = new WindowPlacement { X = 0, Y = 0, Width = 2500, Height = 1400 };
        var display = new DisplayArea(new PixelRect(0, 0, 2560, 1400), Scaling: 2);

        // Act
        var result = DisplayArea.Constrain(placement, [display], fallbackCenter: null);

        // Assert
        await Assert.That(result).IsEqualTo(new WindowPlacement { X = 0, Y = 0, Width = 1280, Height = 700 });
    }
}
