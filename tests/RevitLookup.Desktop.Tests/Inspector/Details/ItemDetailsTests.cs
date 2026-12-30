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
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ItemDetailsTests
{
    [Test]
    public async Task Show_VariantWithNumber_ShowsItsNameValueAndConversions(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await SelectMaterialAreaAsync(desktop, cancellationToken);

        // Assert
        var variant = (ItemRow)window.Inspector.CurrentStep!.SelectedRow!;
        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsTexts.Take(2)).IsEquivalentTo([variant.Name, "System.Double"], CollectionOrdering.Matching);
            await Assert.That(window.DetailsValues["Value"]).IsEqualTo(variant.Value!.Text).And.IsNotEqualTo(variant.Name);
            await Assert.That(window.DetailsValues.Keys).Contains("Length").And.Contains("Angle");
        }
    }

    [Test]
    public async Task Show_VariantWithEnumeration_ShowsArgumentInTitle(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Addin.EntryPoints.GetFirstSample().Value);
        window.Resize(width: 1400, height: 3000);
        await window.WaitForMembersAsync(cancellationToken);
        var member = window.Members.First(static member => member.Member.Name is "GetNextDay");

        // Act
        window.Inspector.CurrentStep!.SelectedRow = member;
        await window.WaitForDetailsAsync(cancellationToken);
        ConnectedDesktop.Settle();
        var firstItems = window.DetailsValues["Contains"];
        member.OpenCommand.Execute(null);
        await window.WaitAsync(() => window.Inspector.CurrentStep is ItemsStep, cancellationToken);
        await SelectAsync(window, index: 0, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(firstItems).IsEqualTo("Sunday: Monday, Monday: Tuesday, Tuesday: Wednesday, …");
            await Assert.That((window.DetailsTexts[0], window.DetailsValues["Value"])).IsEqualTo(("Sunday", "Monday"));
        }
    }

    [Test]
    public async Task Show_ItemOfDictionary_ShowsItsKeyAndValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await SelectAsync(desktop, new Dictionary<string, double> { ["Room 001"] = 12.5, ["Room 002"] = 4 }, index: 1, cancellationToken);

        // Assert
        await Assert.That((window.DetailsTexts[0], window.DetailsValues["Value"])).IsEqualTo(("""["Room 002"]""", "4"));
    }

    [Test]
    public async Task Show_ColorInList_ShowsNotationsAndPictureOfMember(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await SelectAsync(desktop, new List<Color> { new(0, 0, 0), new(239, 167, 174) }, index: 1, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsTexts[0]).IsEqualTo("[1]");
            await Assert.That((window.DetailsValues["HEX"], window.DetailsValues["RGB"])).IsEqualTo(("#EFA7AE", "239, 167, 174"));
            await Assert.That(window.Inspector.Details.Content!.Picture).IsTypeOf<ColorPicture>();
        }
    }

    [Test]
    public async Task Show_CollectionInList_ShowsItsFirstItemsWithoutSecondNumber(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await SelectAsync(desktop, new List<int[]> { Enumerable.Range(1, 40).ToArray() }, index: 0, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((window.DetailsValues["Value"], window.DetailsValues["Contains"])).IsEqualTo(("40 items", "1, 2, 3, …"));
            await Assert.That(window.DetailsValues.Keys).DoesNotContain("Count");
        }
    }

    [Test]
    public async Task Show_ElementInList_ShowsNameAndPictureOfElement(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = desktop.Walls[0];

        // Act
        var window = await SelectAsync(desktop, new List<Element> { wall.Object }, index: 0, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsTexts[0]).IsEqualTo(wall.Name);
            await Assert.That(window.Inspector.Details.Content!.Picture).IsTypeOf<LayersPicture>();
            await Assert.That(window.DetailsValues.Keys).DoesNotContain("Value");
        }
    }

    [Test]
    public async Task Open_VariantWithNumber_ShowsNumberAsValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await SelectMaterialAreaAsync(desktop, cancellationToken);
        var variant = (ItemRow)window.Inspector.CurrentStep!.SelectedRow!;

        // Act
        variant.OpenCommand.Execute(null);
        await window.WaitAsync(() => window.Inspector.Path.Count is 3, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);
        await window.WaitForDetailsAsync(cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That((window.DetailsTexts[0], window.DetailsValues["Value"])).IsEqualTo((variant.Value!.Text, variant.Value.Text));
    }

    private static async Task<MainWindow> SelectMaterialAreaAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Resize(width: 1400, height: 3000);
        await window.WaitForMembersAsync(cancellationToken);
        window.Members.First(static member => member.Member.Name is "GetMaterialArea").OpenCommand.Execute(null);
        await window.WaitAsync(() => window.Inspector.CurrentStep is ItemsStep, cancellationToken);
        await SelectAsync(window, index: 0, cancellationToken);

        return window;
    }

    private static async Task<MainWindow> SelectAsync(ConnectedDesktop desktop, object items, int index, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, items);
        window.Resize(width: 1400, height: 3000);
        await SelectAsync(window, index, cancellationToken);

        return window;
    }

    private static async Task SelectAsync(MainWindow window, int index, CancellationToken cancellationToken)
    {
        await window.WaitAsync(() => !window.IsReplacing && window.VisibleRows.OfType<ItemRow>().ElementAtOrDefault(index) is { IsUnread: false }, cancellationToken);
        window.Inspector.CurrentStep!.SelectedRow = window.VisibleRows.OfType<ItemRow>().ElementAt(index);
        await window.WaitForDetailsAsync(cancellationToken);
        ConnectedDesktop.Settle();
    }
}
