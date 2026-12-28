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
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Settings;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Geometry.Options;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ColorFieldTests
{
    [Test]
    [Arguments("#1E90FF", 0, "#1E90FF")]
    [Arguments("#808080", 1, "#A6A6A6")]
    [Arguments("#808080", -1, "#5A5A5A")]
    [Arguments("#000000", -2, "#000000")]
    [Arguments("#FF0000", 1, "#FF2626")]
    [Arguments("#FFFFFF", 2, "#FFFFFF")]
    public async Task GetShade_Steps_ChangeBrightness(string color, int steps, string expectedShade)
    {
        // Act
        var shade = ColorField.GetShade(Color.Parse(color), steps);

        // Assert
        await Assert.That(PartDefinition.Format(shade)).IsEqualTo(expectedShade);
    }

    [Test]
    public async Task Shade_Click_ChangesSettingOfPart(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage("Solid");
        var shades = window.FindVisible<ColorField>().First().FindVisible<Button>().Where(static button => button.Classes.Contains("shade")).ToArray();
        var expectedCode = (string?)ToolTip.GetTip(shades[^1]);

        // Act
        window.Click(shades[^1]);

        // Assert
        await Assert.That(shades.Select(static shade => (string)shade.Tag!)).IsEquivalentTo(["2", "1", "-1", "-2"], CollectionOrdering.Matching);
        await Assert.That(desktop.GetOptions(ShapeKind.Solid).Style.Parts![0].Color).IsEqualTo(expectedCode);
    }

    [Test]
    [Arguments(PhysicalKey.Escape, "#1E90FF")]
    [Arguments(PhysicalKey.Enter, "#112233")]
    public async Task Palette_Key_RestoresOrAcceptsColor(PhysicalKey key, string expectedColor, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage("Solid");
        var picker = window.FindVisible<ColorPicker>().First();
        window.Click(picker);
        var isOpen = picker.FindVisible<DropDownButton>().Single().Flyout!.IsOpen;

        // Act
        picker.Color = Color.Parse("#112233");
        window.Press(key);

        // Assert
        await Assert.That(isOpen).IsTrue();
        await Assert.That(desktop.GetOptions(ShapeKind.Solid).Style.Parts![0].Color).IsEqualTo(expectedColor);
    }
}
