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

using Autodesk.Revit.DB;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input.Platform;
using Avalonia.Media;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.Model.Units;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class PointPictureTests
{
    [Test]
    [Arguments(WindowTheme.Light)]
    [Arguments(WindowTheme.Dark)]
    public async Task Show_Origin_DrawsPointInColorsOfTheme(WindowTheme theme, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        SelectSettings(desktop, settings => settings with { Theme = theme });
        var window = await OpenFaceAsync(desktop, cancellationToken);

        // Act
        await window.ShowMemberAsync("Origin", cancellationToken);

        // Assert
        var point = FindPoint(window);
        var place = window.GetPlace(point);
        using var frame = window.CaptureRenderedFrame()!;
        var pixels = frame.ReadPixels().Index().Where(pixel => place.Contains(new Point(pixel.Index % frame.PixelSize.Width, pixel.Index / frame.PixelSize.Width))).Select(static pixel => pixel.Item);
        using (Assert.Multiple())
        {
            await Assert.That(pixels).Contains(((ISolidColorBrush)point.AccentBrush!).Color);
            await Assert.That(window.Details.FindVisible<DirectionView>()).IsEmpty();
        }
    }

    [Test]
    public async Task Show_EachVectorOfFace_FollowsSelectionWithoutRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenFaceAsync(desktop, cancellationToken);
        var countBefore = CountRequests();
        var pictures = new List<Type>();

        // Act
        foreach (var name in new[] { "FaceNormal", "Origin", "XVector", "Origin" })
        {
            await window.ShowMemberAsync(name, cancellationToken);
            pictures.Add(window.Details.FindVisible<Control>().Single(static control => control is DirectionView or PointView).GetType());
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(pictures).IsEquivalentTo([typeof(DirectionView), typeof(PointView), typeof(DirectionView), typeof(PointView)], CollectionOrdering.Matching);
            await Assert.That(CountRequests()).IsEqualTo(countBefore);
        }

        int CountRequests() => new[] { "inspection/describe", "inspection/getPreview", "inspection/readMembers", "inspection/convert" }.Sum(desktop.Requests!.Count);
    }

    [Test]
    public async Task UnitSystem_ChangeForSelectedPoint_ChangesCoordinates(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenFaceAsync(desktop, cancellationToken);
        await window.ShowMemberAsync("Origin", cancellationToken);
        var coordinatesBefore = ReadCoordinates(window);

        // Act
        SelectSettings(desktop, static settings => settings with { UnitSystem = UnitSystem.Imperial });
        await window.WaitForMembersAsync(cancellationToken);
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(coordinatesBefore).IsEquivalentTo(FormatOrigin(desktop, ProjectUnits.Metric), CollectionOrdering.Matching);
            await Assert.That(ReadCoordinates(window)).IsEquivalentTo(FormatOrigin(desktop, ProjectUnits.Imperial), CollectionOrdering.Matching);
            await Assert.That(window.DetailsValues["Length"]).IsEqualTo(string.Join(", ", FormatOrigin(desktop, ProjectUnits.Imperial)));
        }
    }

    [Test]
    public async Task Copy_LengthsOfOrigin_TakesAllDigitsOfPictureWithOneUnit(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        SelectSettings(desktop, static settings => settings with { DecimalDigitCount = 2 });
        var window = await OpenFaceAsync(desktop, cancellationToken);
        await window.ShowMemberAsync("Origin", cancellationToken);
        var valueText = window.Details.FindVisible<SelectableTextBlock>().Single(static text => text.DataContext is NamedValue { Name: "Length" });
        var visibleText = window.DetailsValues["Length"];

        // Act
        valueText.SelectAll();
        valueText.Copy();
        ConnectedDesktop.Settle();
        var copiedText = await window.Clipboard!.TryGetTextAsync();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(visibleText).IsEqualTo(JoinWithOneUnit(ReadCoordinates(window)));
            await Assert.That(copiedText).IsEqualTo(JoinWithOneUnit(FormatOrigin(desktop, ProjectUnits.Metric)));
            await Assert.That(copiedText).IsNotEqualTo(visibleText);
        }

        static string JoinWithOneUnit(IEnumerable<string> coordinates) => $"{string.Join(", ", coordinates.Select(static text => text.Replace(" mm", "")))} mm";
    }

    [Test]
    public async Task Show_PointOfSet_DrawsOnlyCommonPoint(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var types = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Views").GroupBy(static view => $"{((View)view.Object).Origin}").ToArray();
        var commonViews = types.First(static type => type.Count() > 1).Take(2).ToArray();
        var differentViews = types.Take(2).Select(static type => type.First()).ToArray();

        // Act
        var hasCommonPicture = await HasPictureAsync(commonViews);
        var hasDifferentPicture = await HasPictureAsync(differentViews);

        // Assert
        await Assert.That((hasCommonPicture, hasDifferentPicture)).IsEqualTo((true, false));

        async Task<bool> HasPictureAsync(SampleElement[] views)
        {
            var window = await desktop.RequestWindowAsync(cancellationToken, [.. views]);
            window.Resize(width: 1400, height: 860);
            await window.WaitForSetAsync(views.Length, cancellationToken);
            window.Comparison.SelectedRow = window.GetComparedRow("Origin");
            ConnectedDesktop.Settle();

            return window.FindVisible<PointView>().Any();
        }
    }

    [Test]
    [Arguments("Views", "Origin")]
    [Arguments("Walls", "Width")]
    public async Task Show_CommonPointOrNumberOfSet_HasNoConverter(string category, string memberName, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var elements = desktop.Addin.Revit.Session.ActiveDocument!.GetElements(category).GroupBy(element => ReadText(element, memberName)).First(static type => type.Count() > 1).Take(2).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. elements]);
        window.Resize(width: 1400, height: 860);
        await window.WaitForSetAsync(elements.Length, cancellationToken);

        // Act
        window.Comparison.SelectedRow = window.GetComparedRow(memberName);
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsValues.Keys).Contains("Value");
            await Assert.That(window.DetailsTexts).DoesNotContain("Converter");
        }
    }

    [Test]
    public async Task UnitSystem_ChangeForPointOfSet_ChangesCoordinates(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var views = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Views").GroupBy(static view => $"{((View)view.Object).Origin}").First(static type => type.Count() > 1).Take(2).ToArray();
        var origin = ((View)views[0].Object).Origin;
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. views]);
        window.Resize(width: 1400, height: 860);
        await window.WaitForSetAsync(views.Length, cancellationToken);
        window.Comparison.SelectedRow = window.GetComparedRow("Origin");
        ConnectedDesktop.Settle();
        var coordinatesBefore = ReadCoordinates(window);

        // Act
        SelectSettings(desktop, static settings => settings with { UnitSystem = UnitSystem.Imperial });
        await window.WaitForSetAsync(views.Length, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(coordinatesBefore).IsEquivalentTo(Format(origin, ProjectUnits.Metric), CollectionOrdering.Matching);
            await Assert.That(ReadCoordinates(window)).IsEquivalentTo(Format(origin, ProjectUnits.Imperial), CollectionOrdering.Matching);
        }
    }

    private static async Task<MainWindow> OpenFaceAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var face = await desktop.GetService<ObjectReader>().OpenAsync($"{desktop.Walls[0].Id}.Geometry[\"Active view\"][0].Faces[0]", documentId: null, cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Resize(width: 1400, height: 860);
        await window.WaitForMembersAsync(cancellationToken);
        window.Inspector.CurrentStep!.OpenTarget(new ObjectTarget { ObjectId = face.ObjectId, Name = face.Name }, isNewWindow: false);
        await window.WaitAsync(() => window.Inspector.CurrentStep!.Rows.Any(static row => row.Name == "FaceNormal"), cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        return window;
    }

    private static void SelectSettings(ConnectedDesktop desktop, Func<GeneralSettings, GeneralSettings> change)
    {
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(change);
        ConnectedDesktop.Settle();
    }

    private static PointView FindPoint(MainWindow window)
    {
        return window.Details.FindVisible<PointView>().Single();
    }

    private static string[] ReadCoordinates(MainWindow window)
    {
        var point = FindPoint(window);

        return [point.XText!, point.YText!, point.ZText!];
    }

    private static IEnumerable<string> FormatOrigin(ConnectedDesktop desktop, ProjectUnits units)
    {
        return Format(SampleGeometry.CreatePoint(desktop.Walls[0].Geometry!.Solid!.Faces[0].Loops[0][0].Start), units);
    }

    private static IEnumerable<string> Format(XYZ point, ProjectUnits units)
    {
        return units.Convert(point)!.Select(static coordinate => coordinate.Text);
    }

    private static string ReadText(SampleElement element, string memberName)
    {
        return $"{element.Object.GetType().GetProperty(memberName)!.GetValue(element.Object)}";
    }
}
