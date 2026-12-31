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

using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Geometry;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Geometry;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Sessions;
using TUnit.Assertions.Enums;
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
        var preview = window.FindVisible<GeometryView>().Single();
        var geometry = preview.Geometry;

        // Act
        var slider = window.FindVisible<Slider>().Last();
        slider.Value = slider.Maximum;
        var isLayoutValid = preview is { IsMeasureValid: true, IsArrangeValid: true };

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(preview.Geometry).IsNotSameReferenceAs(geometry);
            await Assert.That(isLayoutValid).IsTrue();
            await Assert.That(options.Sample).IsSameReferenceAs(sample);
        }

        // Act
        window.OpenPage("Geometry");

        // Assert
        await Assert.That(window.FindVisible<GeometryView>().Select(static view => view.Geometry)).Contains(sample);
    }

    [Test]
    [Arguments(ThemeOption.Light, 0)]
    [Arguments(ThemeOption.Dark, 1)]
    public async Task Preview_FirstOpening_HasThemeOfWindow(ThemeOption theme, int expectedIndex, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => desktop.Addin.Revit.ThemeOption = theme);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.OpenPage("Solid");

        // Assert
        await AssertPreviewAsync(desktop, window, ShapeKind.Solid, expectedIndex);
    }

    [Test]
    [MatrixDataSource]
    public async Task Preview_FirstDisplay_HasEachColorOfItsTheme([Matrix(ThemeOption.Light, ThemeOption.Dark)] ThemeOption theme, [Matrix(0, 1)] int index, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => desktop.Addin.Revit.ThemeOption = theme);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage("Solid");
        FindSwitch(window).SelectedIndex = index;

        foreach (var shape in desktop.GetService<GeometryOptions>().Shapes)
        {
            // The page Geometry removes the view of the previous shape
            window.OpenPage("Geometry");

            // Act
            window.OpenPage(shape.Name);
            var colors = window.PreviewColors;
            FindSwitch(window).SelectedIndex = 1 - index;
            ConnectedDesktop.Settle();
            FindSwitch(window).SelectedIndex = index;
            ConnectedDesktop.Settle();

            // Assert
            await AssertPreviewAsync(desktop, window, shape.Kind, index);
            await Assert.That(colors).IsEquivalentTo(window.PreviewColors, CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments(ThemeOption.Light, 1)]
    [Arguments(ThemeOption.Dark, 0)]
    public async Task Preview_OtherTheme_ChangesPreviewAndColorsOfEachShapePage(ThemeOption theme, int otherIndex, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => desktop.Addin.Revit.ThemeOption = theme);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var windowTheme = window.ActualThemeVariant;
        window.OpenPage("Solid");

        // Act
        FindSwitch(window).SelectedIndex = otherIndex;
        ConnectedDesktop.Settle();

        // Assert
        await AssertPreviewAsync(desktop, window, ShapeKind.Solid, otherIndex);
        await Assert.That(window.ActualThemeVariant).IsEqualTo(windowTheme);
        await Assert.That(window.FindVisible<ColorPicker>().First().ActualThemeVariant).IsEqualTo(windowTheme);

        // Act
        window.OpenPage("Mesh");

        // Assert
        await AssertPreviewAsync(desktop, window, ShapeKind.Mesh, otherIndex);

        // Act
        window.OpenPage("Geometry");

        // Assert
        var windowColors = desktop.GetService<GeometryOptions>().Shapes.Select(shape => (ShapeStyle?)shape.GetColors(ColorSet.All[1 - otherIndex]).Style);
        await Assert.That(window.FindVisible<GeometryView>().Select(ShapeAppearance.GetStyle)).IsEquivalentTo(windowColors);
    }

    [Test]
    [Arguments(Section.Settings)]
    [Arguments(Section.About)]
    public async Task Preview_ThemeOfWindowChanges_HasThemeOfWindow(Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => desktop.Addin.Revit.ThemeOption = ThemeOption.Dark);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage("Solid");
        FindSwitch(window).SelectedIndex = 0;
        window.Open(section);

        // Act
        desktop.Addin.Revit.ThemeOption = ThemeOption.Light;
        await ConnectedDesktop.WaitAsync(() => window.ActualThemeVariant == ThemeVariant.Light, cancellationToken);
        desktop.Addin.Revit.ThemeOption = ThemeOption.Dark;
        await ConnectedDesktop.WaitAsync(() => window.ActualThemeVariant == ThemeVariant.Dark, cancellationToken);
        window.Open(Section.Settings);
        ConnectedDesktop.Settle();

        // Assert
        await AssertPreviewAsync(desktop, window, ShapeKind.Solid, expectedIndex: 1);
    }

    [Test]
    public async Task Preview_WindowCloses_HasThemeOfWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage("Solid");
        FindSwitch(window).SelectedIndex = 1;

        // Act
        window.Close();
        await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage("Solid");

        // Assert
        await AssertPreviewAsync(desktop, window, ShapeKind.Solid, expectedIndex: 0);
    }

    [Test]
    public async Task RestoreDefaults_ChangedColor_IsAvailableForItsTheme(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var solid = desktop.GetOptions(ShapeKind.Solid);
        window.OpenPage("Solid");
        var button = window.FindVisible<Button>().Single(static button => button.Content is "Restore Defaults");
        solid.GetColors(ColorSet.Dark).Parts[0].Color = Color.Parse("#112233");

        // Act
        ConnectedDesktop.Settle();
        var isEnabledForLight = button.IsEffectivelyEnabled;
        FindSwitch(window).SelectedIndex = 1;
        ConnectedDesktop.Settle();
        var isEnabledForDark = button.IsEffectivelyEnabled;
        window.Click(button);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isEnabledForLight).IsFalse();
            await Assert.That(isEnabledForDark).IsTrue();
            await Assert.That(button.IsEffectivelyEnabled).IsFalse();
            await Assert.That(solid.HasChanges).IsFalse();
        }
    }

    private static async Task AssertPreviewAsync(ConnectedDesktop desktop, MainWindow window, ShapeKind kind, int expectedIndex)
    {
        var expectedColors = desktop.GetOptions(kind).GetColors(ColorSet.All[expectedIndex]);
        var expectedTheme = ColorSet.All[expectedIndex].Theme;
        Color[] expectedFills = [window.FindColor("IslandFillBrush", expectedTheme), window.FindColor("SettingsGroupFillBrush", expectedTheme)];
        var preview = window.FindVisible<GeometryView>().Single();
        var previewColors = window.PreviewColors;

        using (Assert.Multiple())
        {
            await Assert.That(FindSwitch(window).SelectedIndex).IsEqualTo(expectedIndex);
            await Assert.That(preview.ActualThemeVariant).IsEqualTo(expectedTheme);
            await Assert.That(ShapeAppearance.GetStyle(preview)).IsSameReferenceAs(expectedColors.Style);
            await Assert.That(previewColors.Where(static color => color.Property is "Border.Background").Select(static color => color.Color)).IsEquivalentTo(expectedFills, CollectionOrdering.Matching);
            await Assert.That(previewColors).Contains(("GeometryView.LineBrush", window.FindColor("TextFillColorPrimaryBrush", expectedTheme)));
            await Assert.That(expectedColors.Parts.Where(static part => part is { HasColor: true, IsVisible: true })).All(part => previewColors.Any(color => color.Property.StartsWith("GeometryView.", StringComparison.Ordinal) && color.Color == part.Color));
            await Assert.That(window.FindVisible<ColorPicker>().Select(static picker => picker.Color)).IsEquivalentTo(expectedColors.Parts.Where(static part => part.HasColor).Select(static part => part.Color));
        }
    }

    private static Segmented FindSwitch(MainWindow window)
    {
        return window.FindVisible<Segmented>().Single(static segmented => AutomationProperties.GetName(segmented) is "Background");
    }
}
