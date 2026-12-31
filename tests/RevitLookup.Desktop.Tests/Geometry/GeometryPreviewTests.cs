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
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using LookupFoundation.UI.Avalonia.Inspection;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Geometry;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Units;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;
using Color = Avalonia.Media.Color;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Desktop.Tests.Geometry;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class GeometryPreviewTests
{
    [Test]
    public async Task ShowInRevit_Door_DrawsBoxWithLookOfSettings(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var options = desktop.GetOptions(ShapeKind.BoundingBox);
        options.GetColors(ColorSet.Light).Parts[0].Color = Color.Parse("#123456");
        var window = await desktop.OpenPictureAsync(desktop.Door, cancellationToken);
        var textBefore = window.ShapesText;

        // Act
        window.Click(window.ShowButton);
        await desktop.WaitForShapesAsync(1, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(textBefore).IsNull();
            await Assert.That(window.ShapesText).IsEqualTo("1 shape in Revit");
            await Assert.That(window.ShowButton.IsChecked).IsTrue();
            await Assert.That(desktop.VisibleShapes.Single().Select(static layer => $"{layer.Part} #{layer.Look.Red:X2}{layer.Look.Green:X2}{layer.Look.Blue:X2} {layer.Look.IsVisible}").Distinct()).IsEquivalentTo(["Surface #123456 True", "Edges #002642 True", "Axes #FF591E True"], CollectionOrdering.Matching);
            await Assert.That(desktop.VisibleShapes.Single().First(static layer => layer.Part is ShapePart.Surface).Look.Transparency).IsEqualTo(0.6);
        }
    }

    [Test]
    public async Task ShowInRevit_VisibleShape_HidesIt(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.ShowDoorAsync(cancellationToken);

        // Act
        window.Click(window.ShowButton);
        await desktop.WaitForShapesAsync(0, cancellationToken);

        // Assert
        await Assert.That(window.ShowButton.IsChecked).IsFalse();
        await Assert.That(window.ShapesText).IsNull();
    }

    [Test]
    public async Task ShowInRevit_ThreeClicks_AppliesLastChoice(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.OpenPictureAsync(desktop.Door, cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Click(window.ShowButton);
        window.Click(window.ShowButton);
        window.Click(window.ShowButton);
        var isCheckedBeforeResponse = window.ShowButton.IsChecked;
        desktop.Addin.Revit.IsDialogOpen = false;
        await desktop.WaitForShapesAsync(1, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isCheckedBeforeResponse).IsTrue();
            await Assert.That(window.ShowButton.IsChecked).IsTrue();
            await Assert.That(desktop.Requests!.Count("geometry/draw")).IsEqualTo(1);
            await Assert.That(desktop.Requests.Count("geometry/hide")).IsEqualTo(0);
        }
    }

    [Test]
    public async Task ShowInRevit_TwoWindows_ShowSameState(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.OpenPictureAsync(desktop.Door, cancellationToken);
        await window.ShowMemberAsync("Location", cancellationToken);
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        await window.WaitAsync(() => desktop.Windows.Count == 2, cancellationToken);
        var secondWindow = desktop.Windows[1];
        secondWindow.Resize(width: 1400, height: 860);
        await secondWindow.WaitForMembersAsync(cancellationToken);
        window.RowList.SelectedItem = null;
        await window.WaitForDetailsAsync(cancellationToken);

        // Act
        window.Click(window.ShowButton);
        await desktop.WaitForShapesAsync(1, cancellationToken);
        var secondTextAfterShow = secondWindow.ShapesText;
        await HideAllAsync(desktop, secondWindow, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(secondTextAfterShow).IsEqualTo("1 shape in Revit");
            await Assert.That(window.ShowButton.IsChecked).IsFalse();
            await Assert.That(window.ShapesText).IsNull();
        }
    }

    [Test]
    public async Task HideAll_TwoShapes_HidesThem(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.ShowDoorAsync(cancellationToken);
        await window.ShowMemberAsync("Location", cancellationToken);
        window.Press(PhysicalKey.Enter);
        await window.WaitForMembersAsync(cancellationToken);
        await window.ShowMemberAsync("Point", cancellationToken);
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => window.Inspector.Details.Picture is GeometryPreviewViewModel, cancellationToken);
        window.Click(window.ShowButton);
        await desktop.WaitForShapesAsync(2, cancellationToken);
        var textBefore = window.ShapesText;

        // Act
        await HideAllAsync(desktop, window, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(textBefore).IsEqualTo("2 shapes in Revit");
            await Assert.That(window.ShapesText).IsNull();
            await Assert.That(window.FindVisible<Button>().Where(static button => button.Content is "Hide All")).IsEmpty().Because("the list closes together with the last shape");
        }
    }

    [Test]
    public async Task Shapes_DoorAndFace_ShowNameAndPath(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        await desktop.ShowDoorAsync(cancellationToken);
        var window = await OpenFacesAsync(desktop, cancellationToken);
        SelectFace(window, 0);
        await window.WaitForDetailsAsync(cancellationToken);
        window.Click(window.ShowButton);
        await desktop.WaitForShapesAsync(2, cancellationToken);
        var shapes = desktop.GetService<DrawnShapes>().Shapes;

        // Act
        window.Click(window.ShapesButton!);

        // Assert
        var rows = window.FindVisible<ItemsControl>().Single(control => ReferenceEquals(control.ItemsSource, shapes)).GetRealizedContainers();
        var texts = rows.Select(static row => string.Join(" | ", row.FindVisible<TextBlock>().Select(static textBlock => textBlock.Text)));

        await Assert.That(texts).IsEquivalentTo(["Single Flush 900 x 2100 | 350211", "PlanarFace | 875211.Geometry[\"Active view\"][0].Faces[0]"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task CloseDocument_VisibleShape_RemovesItFromWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.ShowDoorAsync(cancellationToken);

        // Act
        desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!);
        await desktop.WaitForShapesAsync(0, cancellationToken);
        await window.WaitAsync(() => !window.Explorer.HasDocument, cancellationToken);
        desktop.Addin.Revit.OpenDocument(ModelSize.Medium);
        await window.WaitAsync(() => window.FindVisible<DrawnShapesView>().Any(), cancellationToken);

        // Assert
        await Assert.That(desktop.VisibleShapes).IsEmpty();
        await Assert.That(window.ShapesText).IsNull();
    }

    [Test]
    public async Task Drawing_Failure_ShowsMessageUntilNextAttempt(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.ShowDoorAsync(cancellationToken);

        // Act
        desktop.Addin.Revit.ShouldFailDrawing = true;
        await desktop.WaitForShapesAsync(0, cancellationToken);
        var (failure, isChecked, text) = (window.FindVisible<InfoBar>().Single(), window.ShowButton.IsChecked, window.ShapesText);
        var (title, message) = (failure.Title, failure.Message);
        desktop.Addin.Revit.ShouldFailDrawing = false;
        window.Click(window.ShowButton);
        await desktop.WaitForShapesAsync(1, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(title).IsEqualTo("Drawing failed");
            await Assert.That(message).IsEqualTo("The vertex buffer is invalid.");
            await Assert.That(isChecked).IsFalse();
            await Assert.That(text).IsEqualTo("0 shapes in Revit");
            await Assert.That(window.FindVisible<InfoBar>()).IsEmpty();
            await Assert.That(window.ShapesText).IsEqualTo("1 shape in Revit");
        }
    }

    [Test]
    public async Task ShowInRevit_OpenDialog_ShowsThatRequestWaits(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Door);
        window.Resize(width: 1400, height: 860);
        await desktop.WaitForNextObjectAsync(window, timeProvider, cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Click(window.ShowButton);
        await desktop.ReportWaitAsync(cancellationToken);
        var titles = window.FindVisible<InfoBar>().Select(static infoBar => infoBar.Title).ToArray();
        desktop.Addin.Revit.IsDialogOpen = false;
        await desktop.WaitForShapesAsync(1, cancellationToken);
        await window.WaitAsync(() => !window.FindVisible<InfoBar>().Any(), cancellationToken);

        // Assert
        await Assert.That(titles).IsEquivalentTo(new string?[] { "Waiting for Revit" });
    }

    [Test]
    public async Task ShowInRevit_RefreshDuringDialog_ShowsOneMessageWithoutChangeOfPane(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Door);
        window.Resize(width: 1400, height: 860);
        await desktop.WaitForNextObjectAsync(window, timeProvider, cancellationToken);
        var places = GetPlaces();
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Click(window.ShowButton);
        await desktop.ReportWaitAsync(cancellationToken);
        var titlesOfShape = GetTitles();
        var placesOfShape = GetPlaces();
        window.Inspector.Refresh();
        window.Explorer.RefreshCommand.Execute(null);
        await window.WaitAsync(() => window.Explorer.IsWaiting, cancellationToken);
        var titlesOfRefresh = GetTitles();
        var placesOfRefresh = GetPlaces();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(titlesOfShape).IsEquivalentTo(new string?[] { "Waiting for Revit" });
            await Assert.That(titlesOfRefresh).IsEquivalentTo(new string?[] { "Waiting for Revit" });
            await Assert.That(placesOfShape).IsEquivalentTo(places, CollectionOrdering.Matching);
            await Assert.That(placesOfRefresh).IsEquivalentTo(places, CollectionOrdering.Matching);
        }

        return;

        string?[] GetTitles() => window.FindVisible<InfoBar>().Select(static infoBar => infoBar.Title).ToArray();
        Rect[] GetPlaces() => window.FindVisible<DetailsView>().Single().FindVisible<TextBlock>().Select(textBlock => window.GetPlace(textBlock)).ToArray();
    }

    [Test]
    public async Task Options_FlyoutBesidePicture_ChangesSettingsAndPreview(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.OpenPictureAsync(desktop.Door, cancellationToken);
        var button = window.FindVisible<Button>().Single(static button => ToolTip.GetTip(button) is "Graphic Display Options");
        var picture = window.FindVisible<GeometryPreview>().Single().FindVisible<GeometryView>().Single();
        var edgeColor = picture.EdgeColor;
        window.Click(button);

        // Act
        var options = window.FindVisible<ShapeOptionsView>().Single();
        options.FindVisible<CheckBox>().Single(static checkBox => checkBox.Content is "Edges").IsChecked = false;
        options.FindVisible<Slider>().Single().Value = 30;
        ConnectedDesktop.Settle();

        // Assert
        var style = desktop.GetOptions(ShapeKind.BoundingBox).GetColors(ColorSet.Light).Style;
        var preview = options.FindVisible<GeometryView>().Single();

        using (Assert.Multiple())
        {
            await Assert.That((preview.SurfaceOpacity, preview.EdgeColor)).IsEqualTo((0.7, (Color?)null));
            await Assert.That((picture.SurfaceOpacity, picture.EdgeColor)).IsEqualTo((1, edgeColor)).Because("the picture has the colors of the theme");
            await Assert.That(style.TransparencyPercent).IsEqualTo(30);
            await Assert.That(style.Parts!.Where(static part => !part.IsVisible).Select(static part => part.Part)).IsEquivalentTo([ShapePart.Edges]);
            await Assert.That(options.FindVisible<TextBlock>().Select(static text => text.Text)).Contains("30 %");
        }
    }

    [Test]
    public async Task Picture_ChangedColorsOfSettings_HasColorsOfTheme(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.OpenPictureAsync(desktop.Door, cancellationToken);
        var picture = window.FindVisible<GeometryView>().Single();
        var colors = (picture.SurfaceColor, picture.EdgeColor, picture.AxisColor, picture.SurfaceOpacity);

        // Act
        var options = desktop.GetOptions(ShapeKind.BoundingBox);
        foreach (var part in ColorSet.All.SelectMany(set => options.GetColors(set).Parts))
        {
            part.Color = Color.Parse("#123456");
        }

        options.Sizes[0].Value = 90;
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That((picture.SurfaceColor, picture.EdgeColor, picture.AxisColor, picture.SurfaceOpacity)).IsEqualTo(colors);
        await Assert.That(picture.SurfaceOpacity).IsEqualTo(1);
    }

    [Test]
    public async Task Picture_VertexOfBox_ShowsCoordinatesInSelectedUnits(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenVertexAsync(desktop, cancellationToken);
        var metricTexts = ReadCoordinates();

        // Act
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(static settings => settings with { UnitSystem = UnitSystem.Imperial });
        await window.WaitAsync(() => ReadCoordinates().All(static text => !text.EndsWith("mm", StringComparison.Ordinal)), cancellationToken);
        var imperialTexts = ReadCoordinates();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(metricTexts).IsEquivalentTo(["29000 mm", "17500 mm", "-250 mm"], CollectionOrdering.Matching);
            await Assert.That(imperialTexts).IsEquivalentTo(ProjectUnits.Imperial.Convert(new XYZ(29000 / 304.8, 17500 / 304.8, -250 / 304.8))!.Select(static coordinate => coordinate.Text), CollectionOrdering.Matching);
            await Assert.That(window.FindVisible<GeometryView>()).IsEmpty();
        }

        string[] ReadCoordinates() => window.FindVisible<PointView>().SingleOrDefault() is { } point ? [point.XText!, point.YText!, point.ZText!] : ["mm"];
    }

    [Test]
    public async Task ShowInRevit_VertexOfBox_DrawsAxesWithLookOfSettings(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetOptions(ShapeKind.Point).GetColors(ColorSet.Light).Parts.Single(static part => part.Name is "X axis").Color = Color.Parse("#123456");
        var window = await OpenVertexAsync(desktop, cancellationToken);

        // Act
        window.Click(window.ShowButton);
        await desktop.WaitForShapesAsync(1, cancellationToken);

        // Assert
        var look = desktop.VisibleShapes.Single().First(static layer => layer.Part is ShapePart.XAxis).Look;
        await Assert.That($"#{look.Red:X2}{look.Green:X2}{look.Blue:X2}").IsEqualTo("#123456");
        await Assert.That(window.ShapesText).IsEqualTo("1 shape in Revit");
    }

    [Test]
    public async Task Picture_NextShape_ReplacesPreviousOneInOneStep(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await OpenFacesAsync(desktop, cancellationToken);
        SelectFace(window, 0);
        timeProvider.Advance(DetailsViewModel.RequestDelay);
        await window.WaitForDetailsAsync(cancellationToken);
        var details = window.Inspector.Details;
        var previousPicture = details.Picture;
        var pictures = new List<object?>();
        details.PropertyChanged += (_, eventArgs) =>
        {
            if (eventArgs.PropertyName is nameof(details.Picture))
            {
                pictures.Add(details.Picture);
            }
        };

        // Act
        SelectFace(window, 1);
        timeProvider.Advance(DetailsViewModel.RequestDelay);
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        await Assert.That(previousPicture).IsTypeOf<GeometryPreviewViewModel>();
        await Assert.That(pictures.Single()).IsTypeOf<GeometryPreviewViewModel>();
    }

    [Test]
    public async Task Picture_SlowRevit_ShowsPreviousShapeUntilReplacementDelay(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await OpenFacesAsync(desktop, cancellationToken);
        SelectFace(window, 0);
        timeProvider.Advance(DetailsViewModel.RequestDelay);
        await window.WaitForDetailsAsync(cancellationToken);
        var details = window.Inspector.Details;
        var previousPicture = details.Picture;
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        SelectFace(window, 1);
        timeProvider.Advance(InspectorViewModel.ReplacementDelay - TimeSpan.FromMilliseconds(1));
        ConnectedDesktop.Settle();
        var pictureBeforeDelay = details.Picture;
        timeProvider.Advance(TimeSpan.FromMilliseconds(1));
        await window.WaitAsync(() => details.Picture is PendingPicture, cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = false;
        timeProvider.Advance(InspectorViewModel.ReplacementDelay);
        await window.WaitAsync(() => details.Picture is GeometryPreviewViewModel, cancellationToken);

        // Assert
        await Assert.That(previousPicture).IsTypeOf<GeometryPreviewViewModel>();
        await Assert.That(pictureBeforeDelay).IsSameReferenceAs(previousPicture);
    }

    [Test]
    public async Task Picture_NextSelection_CancelsReadingOfPreviousShape(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenFacesAsync(desktop, cancellationToken);
        var (describeCount, previewCount, cancelCount) = (desktop.Requests!.Count("inspection/describe"), desktop.Requests.Count("inspection/getPreview"), desktop.Requests.Count("$/cancelRequest"));
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        SelectFace(window, 0);
        await window.WaitAsync(() => desktop.Requests.Count("inspection/describe") > describeCount, cancellationToken);
        SelectFace(window, 1);
        await window.WaitAsync(() => desktop.Requests.Count("$/cancelRequest") > cancelCount, cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        await Assert.That(window.Inspector.Details.Picture).IsTypeOf<GeometryPreviewViewModel>();
        await Assert.That(desktop.Requests.Count("inspection/getPreview") - previewCount).IsEqualTo(1).Because("the window doesn't read the shape of the first face");
    }

    [Test]
    public async Task ShowInRevit_NarrowestDetails_EndsTextWithEllipsis(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.OpenPictureAsync(desktop.Door, cancellationToken);
        var text = window.ShowButton.FindVisible<TextBlock>().Single(static text => text.Text is "Show in Revit");
        var isTrimmedInWideDetails = text.TextLayout.TextLines[0].HasCollapsed;

        // Act
        window.MoveSplitter(window.Layout.FindVisible<GridSplitter>().Last(static splitter => splitter.ResizeDirection is GridResizeDirection.Columns), new Vector(1200, 0), hasKeyboard: false);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isTrimmedInWideDetails).IsFalse();
            await Assert.That(text.TextLayout.TextLines[0].HasCollapsed).IsTrue();
            await Assert.That(ToolTip.GetTip(text)).IsEqualTo("Show in Revit");
        }
    }

    [Test]
    public async Task ShowInRevit_Details_StartsOnLineOfOtherTexts(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await desktop.OpenPictureAsync(desktop.Door, cancellationToken);

        // Assert
        var icon = window.ShowButton.FindVisible<SymbolIcon>().Single();
        var title = window.FindVisible<DetailsView>().Single().FindVisible<SelectableTextBlock>().First();
        await Assert.That(window.GetPlace(icon).X).IsEqualTo(window.GetPlace(title).X);
    }

    [Test]
    [Arguments(0)]
    [Arguments(1200)]
    public async Task ShowInRevit_AnyWidthOfDetails_HasCompleteBackground(double narrowing, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.OpenPictureAsync(desktop.Door, cancellationToken);

        // Act
        window.MoveSplitter(window.Layout.FindVisible<GridSplitter>().Last(static splitter => splitter.ResizeDirection is GridResizeDirection.Columns), new Vector(narrowing, 0), hasKeyboard: false);

        // Assert
        foreach (var button in window.FindVisible<GeometryPreview>().Single().FindVisible<Button>())
        {
            await Assert.That(window.GetVisiblePlace(button)).IsEqualTo(window.GetPlace(button));
        }
    }

    private static async Task<MainWindow> OpenVertexAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await OpenItemsAsync(desktop, "BoundingBox[0].Vertices()", cancellationToken);
        window.RowList.SelectedItem = window.RowList.Items.OfType<ItemRow>().First();
        await window.WaitForDetailsAsync(cancellationToken);

        return window;
    }

    private static Task<MainWindow> OpenFacesAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        return OpenItemsAsync(desktop, "Geometry[0][0].Faces", cancellationToken);
    }

    private static async Task<MainWindow> OpenItemsAsync(ConnectedDesktop desktop, string path, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Resize(width: 1400, height: 860);
        await window.WaitForMembersAsync(cancellationToken);
        await window.SearchAsync($"{desktop.Walls[0].Id}.{path}", cancellationToken);
        await window.WaitAsync(() => window.RowList.Items.OfType<ItemRow>().Any(static row => row.Item is not null), cancellationToken);

        return window;
    }

    private static void SelectFace(MainWindow window, int index)
    {
        window.RowList.SelectedItem = window.RowList.Items.OfType<ItemRow>().ElementAt(index);
        ConnectedDesktop.Settle();
    }

    private static async Task HideAllAsync(ConnectedDesktop desktop, MainWindow window, CancellationToken cancellationToken)
    {
        window.Click(window.ShapesButton!);
        window.Click(window.FindVisible<Button>().Single(static button => button.Content is "Hide All"));
        await desktop.WaitForShapesAsync(0, cancellationToken);
    }
}
