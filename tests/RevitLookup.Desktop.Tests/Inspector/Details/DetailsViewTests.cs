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

using System.Globalization;
using System.Windows.Media.Imaging;
using Autodesk.Revit.DB;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using LookupFoundation.UI.Avalonia.Inspection;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Editing;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Model.Units;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;
using Color = Autodesk.Revit.DB.Color;
using QuantityValue = RevitLookup.Contracts.Inspection.Values.QuantityValue;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class DetailsViewTests
{
    private const string LongText = "The wall separates the corridor from the offices and has a fire rating of 60 minutes on both sides.";

    [Test]
    public async Task Show_OpenWall_DescribesObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsTexts.Take(2)).IsEquivalentTo([GetWall(desktop).Name, "Autodesk.Revit.DB.Wall"], CollectionOrdering.Matching);
            await Assert.That(window.DetailsValues).IsEquivalentTo(new Dictionary<string, string> { ["Base types"] = "HostObject, Element" });
        }
    }

    [Test]
    public async Task Show_QuantityInFeet_ShowsInternalValueBesideValueOfDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);
        await window.OpenParametersAsync(cancellationToken);
        var quantity = (QuantityValue)window.GetMember("Length").Member.Value!;

        // Act
        window.Click(window.FindListRow("Length"));
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsValues["Value"]).IsEqualTo(quantity.Text).And.EndsWith(" mm");
            await Assert.That(double.Parse(window.DetailsValues["Internal units"], System.Globalization.CultureInfo.InvariantCulture)).IsEqualTo(quantity.InternalValue);
            await Assert.That(quantity.InternalValue * 304.8).IsEqualTo(quantity.Value).Within(1e-9);
            await Assert.That(window.DetailsValues["Access"]).IsEqualTo("Read-only");
            await Assert.That(window.Details.FindVisible<SelectableTextBlock>().Where(static text => text.DataContext is NamedValue).Select(text => window.GetPlace(text).Left).Distinct()).HasSingleItem().Because("the values of all rows start at one line");
        }
    }

    [Test]
    public async Task Show_ObjectWithThreeErrors_ListsMembersWithMessages(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);

        // Assert
        var texts = window.DetailsTexts;

        await Assert.That(texts.SkipWhile(text => text != "Exceptions")).IsEquivalentTo(
        [
            "Exceptions",
            "GetExternalFileReference()",
            "This Element does not represent an external file.",
            "GetBottomFaces()",
            "The host object is not a roof, a floor, or a ceiling.",
            "GetTopFaces()",
            "The host object is not a roof, a floor, or a ceiling."
        ], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Click_FailureHiddenByEachFilter_SelectsVisibleRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);
        var step = window.Inspector.CurrentStep!;
        step.Rows.OfType<GroupRow>().Single(group => group.Name == "Element").ToggleCommand.Execute(null);
        window.Inspector.Options.SelectedKind = window.Inspector.Options.Kinds.Single(kind => kind.Kind is MemberKind.Property);
        step.SearchText = "Width";
        ConnectedDesktop.Settle();
        var isVisibleBefore = window.Members.Any(member => member.Name == "GetExternalFileReference()");

        // Act
        window.Click(FindFailure(window, "GetExternalFileReference()"));
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        var row = window.FindListRow("GetExternalFileReference()");

        using (Assert.Multiple())
        {
            await Assert.That(isVisibleBefore).IsFalse();
            await Assert.That(step.SelectedRow?.Name).IsEqualTo("GetExternalFileReference()");
            await Assert.That(row.IsSelected).IsTrue();
            await Assert.That(row.IsFocused).IsTrue();
            await Assert.That(window.GetPlace(window.RowList).Contains(window.GetPlace(row).Center)).IsTrue();
            await Assert.That(window.DetailsTexts[0]).IsEqualTo("GetExternalFileReference()");
        }
    }

    [Test]
    public async Task Click_VisibleFailure_PreservesFilters(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);
        var kindOfMember = window.Inspector.Options.Kinds.Single(kind => kind.Kind == window.GetMember("GetTopFaces()").Key.Kind);
        var step = window.Inspector.CurrentStep!;
        window.Inspector.Options.SelectedKind = kindOfMember;
        step.SearchText = "Faces";
        ConnectedDesktop.Settle();

        // Act
        window.Click(FindFailure(window, "GetTopFaces()"));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(step.SelectedRow?.Name).IsEqualTo("GetTopFaces()");
            await Assert.That(step.SearchText).IsEqualTo("Faces");
            await Assert.That(window.Inspector.Options.SelectedKind).IsEqualTo(kindOfMember);
        }
    }

    [Test]
    public async Task Show_Member_ShowsDeclarationAndCost(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);

        // Act
        await window.ShowMemberAsync("Width", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsTexts.Take(2)).IsEquivalentTo(["Width", "double Wall.Width"], CollectionOrdering.Matching);
            await Assert.That(window.DetailsValues["Declared in"]).IsEqualTo("Autodesk.Revit.DB.Wall");
            await Assert.That(window.DetailsValues["Time"]).Matches(@"^\d+(\.\d{1,2})? (ns|μs|ms)$");
            await Assert.That(window.DetailsValues["Allocated size"]).Matches(@"^[\d.]+ (B|KB|MB)$");
            await Assert.That(window.DetailsValues["Length"]).EndsWith(" mm");
            await Assert.That(window.DetailsTexts.Where(text => text is "Declared in" or "Converter" or "Length" or "Performance" or "Time")).IsEquivalentTo(["Declared in", "Converter", "Length", "Performance", "Time"], CollectionOrdering.Matching);
            await Assert.That(window.DetailsTexts).DoesNotContain("Exceptions");
        }
    }

    [Test]
    public async Task Show_MemberWithException_ShowsTypeAndMessage(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);

        // Act
        await window.ShowMemberAsync("GetTopFaces()", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsValues["Exception"]).IsEqualTo("Autodesk.Revit.Exceptions.ArgumentException");
            await Assert.That(window.DetailsValues["Message"]).IsEqualTo("The host object is not a roof, a floor, or a ceiling.");
            await Assert.That(window.DetailsValues.Keys).DoesNotContain("Value");
        }
    }

    [Test]
    public async Task Show_MemberWithoutEvaluation_ExplainsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);

        // Act
        await window.ShowMemberAsync("Flip()", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsTexts).Contains("The call can change the model or take a long time. Revit rejects a change outside a transaction.");
            await Assert.That(window.DetailsValues.Keys).IsEquivalentTo(["Declared in"]);
        }
    }

    [Test]
    public async Task Show_CutText_ReadsFullText(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var text = string.Join(' ', Enumerable.Repeat(LongText, 40));
        var project = ProjectElement.GetInformation(GetDocument(desktop));
        desktop.Change(project, "Address", text);
        var window = await OpenAsync(desktop, project, cancellationToken);

        // Act
        await window.ShowMemberAsync("Address", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.GetMember("Address").Text!.Length).IsLessThan(text.Length);
            await Assert.That(window.DetailsTexts).Contains(text);
            await Assert.That(window.DetailsValues["Length"]).IsEqualTo($"{text.Length:N0} characters");
        }
    }

    [Test]
    public async Task Show_ObjectValue_ShowsClassAndPictureOfObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);

        // Act
        await window.ShowMemberAsync("WallType", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsValues["Class"]).IsEqualTo("Autodesk.Revit.DB.WallType");
            await Assert.That(window.Details.FindVisible<MaterialLayersView>()).HasSingleItem();
        }
    }

    [Test]
    public async Task Show_UnitVector_DrawsDirection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);

        // Act
        await window.ShowMemberAsync("Orientation", cancellationToken);

        // Assert
        await Assert.That(window.Details.FindVisible<DirectionView>()).HasSingleItem();
    }

    [Test]
    public async Task Show_Color_ShowsSampleAndNotations(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var material = GetDocument(desktop).GetElements("Materials")[0];
        desktop.Change(material, "Color", new Color(0x33, 0x66, 0x99));
        var window = await OpenAsync(desktop, material, cancellationToken);

        // Act
        await window.ShowMemberAsync("Color", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Details.FindVisible<ColorSwatch>().Single().Color).IsEqualTo(Avalonia.Media.Color.FromRgb(0x33, 0x66, 0x99));
            await Assert.That(window.DetailsValues["HEX"]).IsEqualTo("#336699");
            await Assert.That(window.DetailsValues["RGB"]).IsEqualTo("51, 102, 153");
            await Assert.That(window.DetailsValues["HSL"]).IsEqualTo("210°, 50 %, 40 %");
        }
    }

    [Test]
    public async Task Show_Enumeration_MarksCurrentValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);

        // Act
        await window.ShowMemberAsync("StructuralUsage", cancellationToken);

        // Assert
        var currentValue = window.Details.FindVisible<SymbolIcon>().Single(icon => icon.DataContext is OptionItem).DataContext;

        using (Assert.Multiple())
        {
            await Assert.That(((OptionItem)currentValue!).Name).IsEqualTo(window.DetailsValues["Value"]);
            await Assert.That(window.DetailsTexts).Contains("Possible values").And.Contains("Shear");
        }
    }

    [Test]
    public async Task Show_Wall_DrawsLayersWithMaterials(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var layers = ((CompoundStructurePreview)GetWall(desktop).CreatePreview(ProjectUnits.Metric)!).Layers;

        // Act
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Details.FindVisible<MaterialLayersView>()).HasSingleItem();
            await Assert.That(window.Details.FindVisible<ColorSwatch>()).Count().IsEqualTo(layers.Count);
            await Assert.That(window.DetailsTexts).Contains(layers[0].Material!);
        }
    }

    [Test]
    public async Task Show_Room_DrawsBoundary(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var room = GetDocument(desktop).GetElements("Rooms")[0];
        var preview = (RoomBoundaryPreview)room.CreatePreview(ProjectUnits.Metric)!;

        // Act
        var window = await OpenAsync(desktop, room, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Details.FindVisible<OutlineView>().Single().Loops!.Select(static loop => loop.Segments.Count)).IsEquivalentTo(preview.Loops.Select(static loop => loop.Segments.Count));
            await Assert.That(window.DetailsValues["Area"]).IsEqualTo(preview.Area.Text);
            await Assert.That(window.DetailsValues["Segments"]).IsEqualTo($"{preview.Loops[0].Segments.Count}");
        }
    }

    [Test]
    public async Task Show_Room_HasArrowsInDefaultColorOfSettings(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var direction = ShapeDefinition.All.Single(static definition => definition.Kind is ShapeKind.CurveLoop).Parts.Single(static part => part.Part is ShapePart.Direction);

        // Act
        var window = await OpenAsync(desktop, GetDocument(desktop).GetElements("Rooms")[0], cancellationToken);

        // Assert
        var boundary = window.Details.FindVisible<OutlineView>().Single();

        await Assert.That(((ISolidColorBrush)boundary.DirectionBrush!).Color).IsEqualTo(direction.DefaultColor!.Value);
    }

    [Test]
    public async Task Show_Sheet_DrawsPlaceOfEachView(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        var sheet = GetDocument(desktop).GetElements("Sheets")[0];
        var preview = (SheetPreview)sheet.CreatePreview(ProjectUnits.Metric)!;

        // Act
        var window = await OpenAsync(desktop, sheet, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Details.FindVisible<SheetView>().Single().Viewports!).Count().IsEqualTo(preview.Viewports.Count);
            await Assert.That(window.DetailsValues["Size"]).IsEqualTo(string.Create(CultureInfo.InvariantCulture, $"{preview.WidthMillimeters} × {preview.HeightMillimeters} mm"));
            await Assert.That(window.DetailsValues["Views"]).IsEqualTo($"{preview.Viewports.Count}");
        }
    }

    [Test]
    public async Task Show_Material_ShowsItsColor(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var material = GetDocument(desktop).GetElements("Materials")[0];
        var color = (ColorPreview)material.CreatePreview(ProjectUnits.Metric)!;

        // Act
        var window = await OpenAsync(desktop, material, cancellationToken);

        // Assert
        await Assert.That(window.Details.FindVisible<ColorSwatch>().Single().Color).IsEqualTo(Avalonia.Media.Color.Parse(color.Color));
    }

    [Test]
    public async Task Show_LargeImage_ReceivesPixelsForPlaceInPane(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, new ItemWithLargeImage(), cancellationToken);

        // Act
        await window.ShowMemberAsync("LargeImage", cancellationToken);

        // Assert
        var image = window.Details.FindVisible<Image>().Single();
        var place = image.FindAncestorOfType<Border>()!;

        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsValues["Size"]).IsEqualTo("4000 × 3000 px");
            await Assert.That(((Bitmap)image.Source!).PixelSize).IsEqualTo(new PixelSize(421, 316)).Because("the height of the place is 158, and a screen has at most two pixels for each unit");
            await Assert.That(place.Bounds.Deflate(place.BorderThickness).Size).IsEqualTo(new Size(276, 158));
        }
    }

    [Test]
    public async Task Click_Layer_OpensMaterial(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var layer = ((CompoundStructurePreview)GetWall(desktop).CreatePreview(ProjectUnits.Metric)!).Layers[0];
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);

        // Act
        window.Click(window.Details.FindVisible<Button>().First(static button => button.DataContext is LayerItem));
        await window.WaitAsync(() => window.Members.Any(static member => member.Declaration.DeclaringType == "Autodesk.Revit.DB.Material"), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Inspector.Path.Select(static step => step.Target.Name)).IsEquivalentTo([$"Wall {GetWall(desktop).Id}", layer.Material!], CollectionOrdering.Matching);
            await Assert.That(window.GetMember("Id").Path).IsEqualTo("Id");
        }
    }

    [Test]
    public async Task Show_RuleOfPerformance_ShowsItsSummary(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var rule = SamplePerformanceRules.All.Single(static rule => rule.Name == "Overlapping walls");

        // Act
        var window = await OpenAsync(desktop, new PerformanceAdviserRuleId(rule.Guid), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rule.Description).IsNotNull();
            await Assert.That(window.DetailsTexts[2]).IsEqualTo(rule.Description).Because("the line is under the name and the class");
        }
    }

    [Test]
    public async Task Show_ObjectWithItems_ShowsTheirNumber(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);

        // Act
        window.Members.Single(static row => row.Member.Name == "Geometry").OpenCommand.Execute(null);
        await window.WaitAsync(() => window.VisibleRows is [ItemRow { IsUnread: false }, ..], cancellationToken);
        ((ItemRow)window.VisibleRows[0]).OpenCommand.Execute(null);
        await window.WaitAsync(() => window.DetailsTexts.Contains("Autodesk.Revit.DB.GeometryElement"), cancellationToken);
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        await Assert.That(window.DetailsValues.GetValueOrDefault("Count")).IsEqualTo("1").Because("the geometry of a wall has one solid");
    }

    [Test]
    public async Task Show_Parameter_ShowsItsGroupAndIdentifier(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);
        await window.OpenParametersAsync(cancellationToken);

        // Act
        await window.ShowMemberAsync("Length", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsTexts[1]).IsEqualTo("double parameter CURVE_ELEM_LENGTH");
            await Assert.That(window.DetailsValues["Group"]).IsEqualTo("Dimensions");
        }
    }

    [Test]
    public async Task Show_SelectionRemoved_DescribesObjectAgain(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);
        await window.ShowMemberAsync("Width", cancellationToken);

        // Act
        window.Click(window.FindListRow("Width"), RawInputModifiers.Control);
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        await Assert.That(window.DetailsTexts[0]).IsEqualTo(GetWall(desktop).Name);
        await Assert.That(window.DetailsTexts).Contains("Exceptions");
    }

    [Test]
    public async Task Show_ObjectOfSet_DescribesObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = GetDocument(desktop).Walls.Where(wall => wall.PreviewKind is PreviewKind.CompoundStructure).Take(2).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, walls[0], walls[1]);
        window.Resize(width: 1400, height: 860);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);
        await window.WaitForDetailsAsync(cancellationToken);
        var textsWithoutSelection = window.DetailsTexts;
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        window.Inspector.Details.IsVisibleInWideWindow = true;

        // Act
        window.Comparison.SelectedRow = window.Comparison.Rows[^1];
        await window.WaitAsync(() => window.Details.FindVisible<MaterialLayersView>().Any(), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(textsWithoutSelection.Take(2)).IsEquivalentTo(["2 objects", "Autodesk.Revit.DB.Wall"], CollectionOrdering.Matching);
            await Assert.That(window.DetailsTexts.Take(2)).IsEquivalentTo([walls[1].Name, "Autodesk.Revit.DB.Wall"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task IsVisibleInWideWindow_Table_HasSeparateSetting(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0], desktop.Walls[1]);
        window.Resize(width: 1400, height: 860);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);

        // Act
        var states = new List<bool>();
        foreach (var layout in new[] { ComparisonLayout.List, ComparisonLayout.Table, ComparisonLayout.Charts, ComparisonLayout.List })
        {
            window.Inspector.Comparison.Layout = layout;
            ConnectedDesktop.Settle();
            states.Add(window.FindVisible<DetailsView>().Any());
        }

        // Assert
        await Assert.That(states).IsEquivalentTo([true, false, false, true], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Show_MemberOfSet_DescribesItsNumbers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = GetDocument(desktop).Walls.Take(30).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, [..walls]);
        window.Resize(width: 1400, height: 860);
        await window.WaitForSetAsync(walls.Length, cancellationToken);

        // Act
        window.Comparison.SelectedRow = window.Comparison.Rows.OfType<ComparedRow>().Single(row => row.Name == "Length");
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        var lengths = window.Comparison.Comparison.Members.Single(member => member.Declaration.Name == "Length").Shares.Select(share => share.Number!.Value).ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsValues["Minimum"]).IsEqualTo($"{lengths.Min()} mm");
            await Assert.That(window.DetailsValues["Maximum"]).IsEqualTo($"{lengths.Max()} mm");
        }
    }

    [Test]
    public async Task Show_Collection_DescribesCollection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);

        // Act
        window.GetMember("GetValidTypes()").OpenCommand.Execute(null);
        await window.WaitAsync(() => window.DetailsTexts is ["GetValidTypes() (96)", { Length: > 0 }, ..], cancellationToken);

        // Assert
        await Assert.That(window.DetailsTexts[1]).IsEqualTo("System.Collections.Generic.List<Autodesk.Revit.DB.ElementId>");
    }

    [Test]
    public async Task Select_EachRowWithArrowKey_RequestsOnlyLastValue(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var elements = new ObjectWithElements(desktop.Walls);
        var window = await desktop.RequestWindowAsync(cancellationToken, elements);
        window.Resize(width: 1400, height: 860);
        await window.WaitForMembersAsync(cancellationToken);
        timeProvider.Advance(DetailsViewModel.RequestDelay);
        await window.WaitForDetailsAsync(cancellationToken);
        window.Select("Element1");
        var countBefore = desktop.Requests!.Count("inspection/describe");

        // Act
        for (var index = 0; index < 3; index++)
        {
            timeProvider.Advance(DetailsViewModel.RequestDelay - TimeSpan.FromMilliseconds(1));
            window.Press(PhysicalKey.ArrowDown);
        }

        var titleBeforeRequest = window.DetailsTexts[0];
        var countDuringMovement = desktop.Requests.Count("inspection/describe");
        timeProvider.Advance(DetailsViewModel.RequestDelay);
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(titleBeforeRequest).IsEqualTo(nameof(ObjectWithElements)).Because("the previous description is visible until the next one is complete");
            await Assert.That(countDuringMovement).IsEqualTo(countBefore);
            await Assert.That(desktop.Requests.Count("inspection/describe")).IsEqualTo(countBefore + 1);
            await Assert.That(window.Inspector.CurrentStep!.SelectedRow!.Name).IsEqualTo(nameof(ObjectWithElements.Element4));
            await Assert.That(window.DetailsValues["Class"]).IsEqualTo("Autodesk.Revit.DB.Wall");
        }
    }

    [Test]
    public async Task Show_ValueOfList_SendsNoRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);
        var countBefore = desktop.Requests!.Count("inspection/describe") + desktop.Requests.Count("inspection/getPreview") + desktop.Requests.Count("inspection/readMembers");

        // Act
        await window.ShowMemberAsync("Width", cancellationToken);
        await window.ShowMemberAsync("Orientation", cancellationToken);
        await window.ShowMemberAsync("GetSideFaces()", cancellationToken);

        // Assert
        await Assert.That(desktop.Requests.Count("inspection/describe") + desktop.Requests.Count("inspection/getPreview") + desktop.Requests.Count("inspection/readMembers")).IsEqualTo(countBefore);
    }

    [Test]
    public async Task Show_HiddenPane_SendsNoRequestUntilItIsVisible(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1400, height: 860);
        window.Press(PhysicalKey.F4);

        // Act
        await desktop.Addin.OpenWindowAsync([GetWall(desktop).Object]);
        await window.WaitForMembersAsync(cancellationToken);
        timeProvider.Advance(DetailsViewModel.RequestDelay);
        ConnectedDesktop.Settle();
        var countOfHiddenPane = desktop.Requests!.Count("inspection/getPreview");
        window.Press(PhysicalKey.F4);
        timeProvider.Advance(DetailsViewModel.RequestDelay);
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(countOfHiddenPane).IsEqualTo(0);
            await Assert.That(desktop.Requests.Count("inspection/getPreview")).IsEqualTo(1);
            await Assert.That(window.Details.FindVisible<MaterialLayersView>()).HasSingleItem();
        }
    }

    [Test]
    public async Task Refresh_ObjectWithPicture_ShowsPreviousPictureUntilResponse(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWall(desktop));
        window.Resize(width: 1400, height: 860);
        await window.WaitForMembersAsync(cancellationToken);
        timeProvider.Advance(DetailsViewModel.RequestDelay);
        await window.WaitForDetailsAsync(cancellationToken);
        var pictures = new List<Picture?>();
        window.Inspector.Details.PropertyChanged += (_, eventArgs) =>
        {
            if (eventArgs.PropertyName is nameof(DetailsViewModel.Content))
            {
                pictures.Add(window.Inspector.Details.Content?.Picture);
            }
        };

        // Act
        window.Press(PhysicalKey.F5);
        await window.WaitAsync(() => window.Inspector.Details.ReadCommand.IsRunning, cancellationToken);
        timeProvider.Advance(DetailsViewModel.RequestDelay);
        await window.WaitAsync(() => desktop.Requests!.Count("inspection/getPreview") == 2, cancellationToken);
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        await Assert.That(pictures).IsNotEmpty().And.All(picture => picture is LayersPicture).Because("an empty pane between two pictures flickers");
    }

    [Test]
    public async Task Show_ObjectClosed_IsEmpty(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);

        // Act
        window.Inspector.Open([]);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.DetailsTexts).IsEmpty();
    }

    [Test]
    public async Task Show_NextObject_ShowsPreviousObjectUntilReplacementDelay(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWall(desktop));
        window.Resize(width: 1400, height: 860);
        await window.WaitForMembersAsync(cancellationToken);
        timeProvider.Advance(DetailsViewModel.RequestDelay);
        await window.WaitForDetailsAsync(cancellationToken);
        var typeId = ((ObjectValue)window.GetMember("WallType").Member.Value!).ObjectId;
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Inspector.Open([typeId]);
        timeProvider.Advance(InspectorViewModel.ReplacementDelay - TimeSpan.FromMilliseconds(1));
        ConnectedDesktop.Settle();
        var titleBeforeDelay = window.Inspector.Details.Content?.Title;
        timeProvider.Advance(TimeSpan.FromMilliseconds(1));
        await window.WaitAsync(() => window.Inspector.Details.Content is null, cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = false;
        timeProvider.Advance(InspectorViewModel.ReplacementDelay);
        await window.WaitAsync(() => window.Inspector.Details.Content is not null, cancellationToken);

        // Assert
        await Assert.That(titleBeforeDelay).IsEqualTo(GetWall(desktop).Name);
        await Assert.That(window.DetailsTexts[1]).IsEqualTo("Autodesk.Revit.DB.WallType");
    }

    [Test]
    public async Task Show_DeletedValue_ShowsDataOfList(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var room = GetDocument(desktop).GetElements("Rooms")[0];
        var door = GetDocument(desktop).GetElements("Doors").First(door => ((FamilyInstance)door.Object).Room?.Id == room.ObjectId);
        var window = await OpenAsync(desktop, door, cancellationToken);

        // The event about the change comes after the request
        ModelCommands.Delete(desktop.Addin.Revit, [room]);

        // Act
        await window.ShowMemberAsync("Room", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsValues.Keys).Contains("Value").And.DoesNotContain("Class");
            await Assert.That(window.Details.FindVisible<Skeleton>()).IsEmpty();
        }
    }

    [Test]
    public async Task Click_CheckOfRule_OpensReturnedObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var rule = SamplePerformanceRules.All.Single(static rule => rule.Name == "Overlapping walls");
        var elementCount = rule.Check(GetDocument(desktop)).Count();
        var window = await OpenAsync(desktop, new PerformanceAdviserRuleId(rule.Guid), cancellationToken);

        // Act
        window.Click(window.Details.FindVisible<Button>().Single(button => button.Content is "Check the Model"));
        await window.WaitForSetAsync(elementCount, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.Path.Select(openStep => openStep.Target.Name)).IsEquivalentTo(["Overlapping walls", $"Check the Model ({elementCount})"], CollectionOrdering.Matching);
        await Assert.That(window.DetailsTexts[0]).IsEqualTo($"Check the Model ({elementCount})");
    }

    [Test]
    public async Task Show_Element_ExcludesCommandsWithKeys(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);

        // Assert
        await Assert.That(window.OpenedObject!.Actions).IsNotEmpty();
        await Assert.That(window.Inspector.Details.Content!.Actions).IsEmpty();
    }

    [Test]
    public async Task Copy_NameOfType_ContainsOnlyVisibleCharacters(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, GetWall(desktop), cancellationToken);
        await window.ShowMemberAsync("Width", cancellationToken);
        var valueText = window.Details.FindVisible<SelectableTextBlock>().Single(text => text.DataContext is NamedValue { Name: "Declared in" });

        // Act
        valueText.SelectAll();
        valueText.Copy();
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(await window.Clipboard!.TryGetTextAsync()).IsEqualTo("Autodesk.Revit.DB.Wall");
    }

    private static async Task<MainWindow> OpenAsync(ConnectedDesktop desktop, object item, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, item);
        window.Resize(width: 1400, height: 860);
        await window.WaitForMembersAsync(cancellationToken);
        await window.WaitForDetailsAsync(cancellationToken);
        await window.WaitForSummaryAsync(cancellationToken);

        return window;
    }

    private static Button FindFailure(MainWindow window, string name)
    {
        return window.Details.FindVisible<Button>().Single(button => button.DataContext is MemberRow member && member.Name == name);
    }

    private static SampleDocument GetDocument(ConnectedDesktop desktop)
    {
        return desktop.Addin.Revit.Session.ActiveDocument!;
    }

    private static SampleElement GetWall(ConnectedDesktop desktop)
    {
        return GetDocument(desktop).Walls[0];
    }

    /// <summary>
    ///     Represents an item of the ribbon whose image has more pixels than the pane.
    /// </summary>
    private sealed class ItemWithLargeImage
    {
        public BitmapImage LargeImage => new(new SampleImage(4000, 3000));
    }
}
