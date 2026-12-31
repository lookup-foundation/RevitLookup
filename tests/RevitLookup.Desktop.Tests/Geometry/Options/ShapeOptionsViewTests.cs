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
using Avalonia.Styling;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Geometry;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Settings;
using RevitLookup.Playground.Revit.Sessions;
using TUnit.Assertions.Enums;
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
        await Assert.That(desktop.GetOptions(ShapeKind.Solid).GetColors(ColorSet.Light).Style.Parts![0].Color).IsEqualTo(expectedCode);
    }

    [Test]
    [Arguments(ThemeOption.Light, WindowTheme.Dark, 0)]
    [Arguments(ThemeOption.Dark, WindowTheme.Light, 1)]
    public async Task Preview_EachOpening_HasColorsOfBackgroundInRevit(ThemeOption revitTheme, WindowTheme windowTheme, int expectedIndex, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => desktop.Addin.Revit.ThemeOption = revitTheme);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { Theme = windowTheme });
        var window = await desktop.OpenPictureAsync(desktop.Door, cancellationToken);
        var button = window.FindVisible<Button>().Single(static button => ToolTip.GetTip(button) is "Graphic Display Options");
        var options = desktop.GetOptions(ShapeKind.BoundingBox);

        // Act
        var first = OpenOptions();
        first.Switch.SelectedIndex = 1 - expectedIndex;
        ConnectedDesktop.Settle();
        var (chosenTheme, chosenStyle) = (first.Preview.ActualThemeVariant, ShapeAppearance.GetStyle(first.Preview));
        button.Flyout!.Hide();
        ConnectedDesktop.Settle();
        var second = OpenOptions();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(first.Index).IsEqualTo(expectedIndex);
            await Assert.That(chosenTheme).IsEqualTo(ColorSet.All[1 - expectedIndex].Theme);
            await Assert.That(chosenStyle).IsSameReferenceAs(options.GetColors(ColorSet.All[1 - expectedIndex]).Style);
            await Assert.That(second.Index).IsEqualTo(expectedIndex);
            await Assert.That(second.Preview.ActualThemeVariant).IsEqualTo(ColorSet.All[expectedIndex].Theme);
            await Assert.That(ShapeAppearance.GetStyle(second.Preview)).IsSameReferenceAs(options.GetColors(ColorSet.All[expectedIndex]).Style);
            await Assert.That(window.ActualThemeVariant).IsEqualTo(windowTheme is WindowTheme.Dark ? ThemeVariant.Dark : ThemeVariant.Light);
        }

        (Segmented Switch, GeometryView Preview, int Index) OpenOptions()
        {
            window.Click(button);
            var view = window.FindVisible<ShapeOptionsView>().Single();
            var backgroundSwitch = view.FindVisible<Segmented>().Single();

            return (backgroundSwitch, view.FindVisible<GeometryView>().Single(), backgroundSwitch.SelectedIndex);
        }
    }

    [Test]
    [MatrixDataSource]
    public async Task Preview_EachOpening_HasEachColorOfItsTheme([Matrix(WindowTheme.Light, WindowTheme.Dark)] WindowTheme windowTheme, [Matrix(ThemeOption.Light, ThemeOption.Dark)] ThemeOption revitTheme, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => desktop.Addin.Revit.ThemeOption = revitTheme);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { Theme = windowTheme });
        var window = await desktop.OpenPictureAsync(desktop.Door, cancellationToken);
        var button = window.FindVisible<Button>().Single(static button => ToolTip.GetTip(button) is "Graphic Display Options");
        var index = revitTheme is ThemeOption.Dark ? 1 : 0;

        // Act
        window.Click(button);
        var colors = window.PreviewColors;
        var backgroundSwitch = window.FindVisible<ShapeOptionsView>().Single().FindVisible<Segmented>().Single();
        backgroundSwitch.SelectedIndex = 1 - index;
        ConnectedDesktop.Settle();
        backgroundSwitch.SelectedIndex = index;
        ConnectedDesktop.Settle();
        var colorsAfterReturn = window.PreviewColors;
        button.Flyout!.Hide();
        ConnectedDesktop.Settle();
        window.Click(button);

        // Assert
        var expectedTheme = ColorSet.All[index].Theme;
        var expectedParts = desktop.GetOptions(ShapeKind.BoundingBox).GetColors(ColorSet.All[index]).Parts.Where(static part => part is { HasColor: true, IsVisible: true });
        using (Assert.Multiple())
        {
            await Assert.That(colors.First(static color => color.Property is "Border.Background").Color).IsEqualTo(window.FindColor("FlyoutPresenterBackground", expectedTheme));
            await Assert.That(colors).Contains(("GeometryView.LineBrush", window.FindColor("TextFillColorPrimaryBrush", expectedTheme)));
            await Assert.That(colors).IsEquivalentTo(colorsAfterReturn, CollectionOrdering.Matching);
            await Assert.That(colors).IsEquivalentTo(window.PreviewColors, CollectionOrdering.Matching);
            await Assert.That(expectedParts).All(part => colors.Any(color => color.Property.StartsWith("GeometryView.", StringComparison.Ordinal) && color.Color == part.Color));
        }
    }

    [Test]
    public async Task Preview_BackgroundOfRevitChanges_HasItsColors(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => desktop.Addin.Revit.ThemeOption = ThemeOption.Light);
        var window = await desktop.OpenPictureAsync(desktop.Door, cancellationToken);
        var button = window.FindVisible<Button>().Single(static button => ToolTip.GetTip(button) is "Graphic Display Options");
        var shapes = desktop.GetService<DrawnShapes>();

        // Act
        window.Click(button);
        var indexAtStart = ReadIndex();
        await ChangeThemeAsync(ThemeOption.Dark, ColorSet.Dark);
        var indexWhileOpen = ReadIndex();
        button.Flyout!.Hide();
        await ChangeThemeAsync(ThemeOption.Light, ColorSet.Light);
        window.Click(button);
        var indexAfterFirstClose = ReadIndex();
        button.Flyout.Hide();
        await ChangeThemeAsync(ThemeOption.Dark, ColorSet.Dark);
        window.Click(button);

        // Assert
        await Assert.That((indexAtStart, indexWhileOpen, indexAfterFirstClose, ReadIndex())).IsEqualTo((0, 1, 0, 1));

        int ReadIndex() => window.FindVisible<ShapeOptionsView>().Single().FindVisible<Segmented>().Single().SelectedIndex;

        async Task ChangeThemeAsync(ThemeOption theme, ColorSet expectedSet)
        {
            desktop.Addin.Revit.ThemeOption = theme;
            await ConnectedDesktop.WaitAsync(() => shapes.ColorSet == expectedSet, cancellationToken);
            ConnectedDesktop.Settle();
        }
    }
}
