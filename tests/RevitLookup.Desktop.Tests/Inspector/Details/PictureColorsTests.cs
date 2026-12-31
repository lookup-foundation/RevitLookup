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
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Geometry;
using RevitLookup.Desktop.Windows;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

/// <summary>
///     Tests the colors of the pictures in Details.
/// </summary>
[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class PictureColorsTests
{
    [Test]
    [MatrixDataSource]
    public async Task Show_AnotherAccentColor_DrawsTheSamePicture(
        [Matrix(WindowTheme.Light, WindowTheme.Dark)] WindowTheme theme,
        [Matrix(nameof(PointView), nameof(DirectionView), nameof(OutlineView), nameof(SheetView), nameof(GeometryView))] string pictureName,
        CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var settings = desktop.GetService<SettingsFile<GeneralSettings>>();
        settings.Update(current => current with { Theme = theme, HasWindowsAccentColor = false });
        var window = await OpenPictureAsync(desktop, pictureName, cancellationToken);
        var (windowBefore, pictureBefore) = Draw(window);

        // Act
        foreach (var (key, _) in AccentColors.Default)
        {
            Avalonia.Application.Current!.Resources[key] = Color.Parse("#E81123");
        }

        ConnectedDesktop.Settle();
        var (windowAfter, pictureAfter) = Draw(window);
        settings.Update(static current => current with { HasWindowsAccentColor = true });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(windowAfter.SequenceEqual(windowBefore)).IsFalse().Because("the controls of the window have the accent color");
            await Assert.That(pictureBefore.Distinct().Count()).IsGreaterThan(2).Because("the picture has lines and a background");
            await Assert.That(pictureAfter.SequenceEqual(pictureBefore)).IsTrue();
        }
    }

    [Test]
    [Arguments(WindowTheme.Light)]
    [Arguments(WindowTheme.Dark)]
    public async Task Show_Arrows_HaveDefaultColorOfSettings(WindowTheme theme, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(current => current with { Theme = theme });
        var colorSet = ColorSet.All.Single(set => set.Theme == (theme is WindowTheme.Dark ? ThemeVariant.Dark : ThemeVariant.Light));
        var axisColor = desktop.GetOptions(ShapeKind.BoundingBox).GetColors(colorSet).Parts.Single(static part => part.Name is "Axes").Color;
        var directionColor = desktop.GetOptions(ShapeKind.CurveLoop).GetColors(colorSet).Parts.Single(static part => part.Name is "Direction").Color;

        // Act
        var window = await OpenPictureAsync(desktop, nameof(GeometryView), cancellationToken);
        var boxColor = window.Details.FindVisible<GeometryView>().Single().AxisColor;
        await OpenPictureAsync(desktop, nameof(OutlineView), cancellationToken);
        var boundaryBrush = window.Details.FindVisible<OutlineView>().Single().DirectionBrush;

        // Assert
        await Assert.That(boxColor).IsEqualTo(axisColor);
        await Assert.That((boundaryBrush as ISolidColorBrush)?.Color).IsEqualTo(directionColor);
    }

    [Test]
    [Arguments(WindowTheme.Light)]
    [Arguments(WindowTheme.Dark)]
    public async Task Show_RoundSolid_HasLineAlongBothSides(WindowTheme theme, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(current => current with { Theme = theme });
        var plant = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Planting").First(static plant => plant.Name.Contains("Boxwood"));
        var window = await desktop.OpenPictureAsync(plant, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);
        await window.SearchAsync($"{plant.Id}.Geometry[0]", cancellationToken);
        await window.WaitAsync(() => window.RowList.Items.OfType<ItemRow>().Any(static row => row.Item is not null), cancellationToken);

        // Act
        window.RowList.SelectedItem = window.RowList.Items.OfType<ItemRow>().First();
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        var picture = window.Details.FindVisible<GeometryView>().Single();
        var place = window.GetPlace(picture);
        using var frame = window.CaptureRenderedFrame()!;
        var middleRow = frame.ReadPixels().Skip((int)place.Center.Y * frame.PixelSize.Width).Take((int)place.Right).Skip((int)place.X + 1).ToArray();
        var background = middleRow[0];

        await Assert.That(FindFirstLine(middleRow)).Contains(picture.EdgeColor!.Value);
        await Assert.That(FindFirstLine(middleRow.Reverse())).Contains(picture.EdgeColor!.Value);

        // The edges of a line are blended with the background and with the surface
        Color[] FindFirstLine(IEnumerable<Color> pixels) => pixels.SkipWhile(color => color == background).Take(3).ToArray();
    }

    private static async Task<MainWindow> OpenPictureAsync(ConnectedDesktop desktop, string pictureName, CancellationToken cancellationToken)
    {
        var document = desktop.Addin.Revit.Session.ActiveDocument!;
        var (item, memberName) = pictureName switch
        {
            nameof(PointView) => (document.GetElements("Views")[0], "Origin"),
            nameof(DirectionView) => (document.Walls[0], "Orientation"),
            nameof(OutlineView) => (document.GetElements("Rooms")[0], null),
            nameof(SheetView) => (document.GetElements("Sheets")[0], null),
            _ => (desktop.Door, (string?)null)
        };

        var window = await desktop.OpenPictureAsync(item, cancellationToken);
        if (memberName is not null)
        {
            await window.WaitForMembersAsync(cancellationToken);
            await window.ShowMemberAsync(memberName, cancellationToken);
        }

        return window;
    }

    private static (Color[] Window, Color[] Picture) Draw(MainWindow window)
    {
        var picture = window.Details.FindVisible<Control>().Single(static control => control is PointView or DirectionView or OutlineView or SheetView or GeometryView);
        var place = window.GetPlace(picture);
        using var frame = window.CaptureRenderedFrame()!;
        var pixels = frame.ReadPixels();
        var width = frame.PixelSize.Width;

        return (pixels, pixels.Where((_, index) => place.Contains(new Point(index % width, index / width))).ToArray());
    }
}
