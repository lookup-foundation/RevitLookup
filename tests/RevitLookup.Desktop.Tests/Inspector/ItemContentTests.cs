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
using Avalonia.Controls;
using LookupEngine.Abstractions.Decomposition;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ItemContentTests
{
    [Test]
    public async Task Show_CollectionWithValuesOfSeveralTypes_ShowsNumbersAndValuesLikeMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = desktop.Walls[0];
        var items = new List<object?> { "Brick", 42, true, null, string.Empty, new Color(239, 167, 174), new XYZ(1, 2, 3), ElementId.InvalidElementId, wall.Object };

        // Act
        var window = await OpenAsync(desktop, items, items.Count, cancellationToken);

        // Assert
        var rows = GetItems(window);
        using (Assert.Multiple())
        {
            await Assert.That(rows.Select(static row => row.Name)).IsEquivalentTo(Enumerable.Range(0, items.Count).Select(static index => $"[{index}]"), CollectionOrdering.Matching);
            await Assert.That(rows.Take(8).Select(static row => row.Value!.Text)).IsEquivalentTo(["Brick", "42", "true", "null", "", "#EFA7AE", "1, 2, 3", "no element"], CollectionOrdering.Matching);
            await Assert.That(rows[5].Value).IsTypeOf<ColorValue>();
            await Assert.That(rows[6].Value).IsTypeOf<VectorValue>();
            await Assert.That(rows[8].Value).IsTypeOf<LinkValue>();
            await Assert.That(rows[8].Value!.Text).Contains(wall.Name).And.Contains($"{wall.Id}");
            await Assert.That(ReadVisibleTexts(window, rows[8])).Contains("[8]").And.Contains($"{wall.Id}");
        }
    }

    [Test]
    public async Task Show_Dictionary_ShowsKeysAndValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var areas = new Dictionary<string, double> { ["Room 001"] = 12.5, ["Studs at 16\""] = 4 };

        // Act
        var window = await OpenAsync(desktop, areas, areas.Count, cancellationToken);

        // Assert
        await Assert.That(ReadRows(window)).IsEquivalentTo([("""["Room 001"]""", "12.5"), ("""["Studs at 16\""]""", "4")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Show_DictionaryWithNumbersAsKeys_ShowsThemWithoutQuotationMarks(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var names = new Dictionary<int, string> { [512] = "Core" };

        // Act
        var window = await OpenAsync(desktop, names, names.Count, cancellationToken);

        // Assert
        await Assert.That(ReadRows(window)).IsEquivalentTo([("[512]", "Core")]);
    }

    [Test]
    public async Task Show_CollectionsInCollection_ShowsNumberOfTheirItems(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var collections = new List<int[]> { Array.Empty<int>(), new[] { 1, 2, 3 }, Enumerable.Range(0, 40).ToArray() };

        // Act
        var window = await OpenAsync(desktop, collections, collections.Count, cancellationToken);

        // Assert
        await Assert.That(ReadRows(window)).IsEquivalentTo([("[0]", "0 items"), ("[1]", "3 items"), ("[2]", "40 items")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Open_BoundingBoxOfWall_ShowsNamesOfVariantsAndObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenMemberAsync(desktop, desktop.Walls[0], "BoundingBox", cancellationToken);

        // Assert
        var rows = GetItems(window);
        using (Assert.Multiple())
        {
            await Assert.That(window.Inspector.CurrentStep!.Rows.Count).IsEqualTo(2).Because("the page shows only the variants");
            await Assert.That(rows.Select(static row => row.Name)).IsEquivalentTo(["Model", "Active view"], CollectionOrdering.Matching);
            await Assert.That(rows.Select(static row => row.Value)).ContainsOnly(static value => value is LinkValue);
        }
    }

    [Test]
    public async Task Open_VariantsWithEnumeration_ShowsArgumentsAndValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenMemberAsync(desktop, desktop.Addin.EntryPoints.GetFirstSample().Value, "GetNextDay", cancellationToken);

        // Assert
        await Assert.That(ReadRows(window).Take(2)).IsEquivalentTo([("Sunday", "Monday"), ("Monday", "Tuesday")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Show_VariantsWithElements_ShowsNamesOfVariantsAndElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Walls.Take(2).ToArray();
        var styles = Variants.Values<Element>(2).Add(walls[0].Object, "Cut").Add(walls[1].Object, "Projection");

        // Act
        var window = await OpenVariantsAsync(desktop, styles, cancellationToken);

        // Assert
        var rows = GetItems(window);
        using (Assert.Multiple())
        {
            await Assert.That(rows.Select(static row => row.Name)).IsEquivalentTo(["Cut", "Projection"], CollectionOrdering.Matching);
            await Assert.That(rows[0].Value!.Text).Contains($"{walls[0].Id}");
            await Assert.That(rows[1].Value!.Text).Contains($"{walls[1].Id}");
        }
    }

    [Test]
    public async Task Show_VariantWithQuotationMark_ShowsItsName(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var variants = Variants.Values<string>(2).Add("Brick", "Studs at 16\"").Add("Air", @"A\B");

        // Act
        var window = await OpenVariantsAsync(desktop, variants, cancellationToken);

        // Assert
        await Assert.That(ReadRows(window)).IsEquivalentTo([("Studs at 16\"", "Brick"), (@"A\B", "Air")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Show_VariantWithQuantity_ShowsOnlyItsNameInFirstColumn(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var solid = GetSolid(desktop);
        var variants = Variants.Values<Solid>(2).Add(solid, "Model").Add(solid, "Active view");

        // Act
        var window = await OpenVariantsAsync(desktop, variants, cancellationToken);

        // Assert
        var rows = GetItems(window);
        using (Assert.Multiple())
        {
            await Assert.That(rows.Select(static row => row.Name)).IsEquivalentTo(["Model", "Active view"], CollectionOrdering.Matching);
            await Assert.That(rows.Select(static row => row.Value!.Text)).ContainsOnly(static text => text.StartsWith("Solid, ") && text.EndsWith(" m³"));
        }
    }

    [Test]
    public async Task Show_CurveLoop_ShowsItsCurvesWithLengths(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var curveLoop = GetSolid(desktop).Faces.Cast<Face>().First().GetEdgesAsCurveLoops()[0];

        // Act
        var window = await OpenAsync(desktop, curveLoop, itemCount: 4, cancellationToken);

        // Assert
        var rows = GetItems(window);
        using (Assert.Multiple())
        {
            await Assert.That(rows.Select(static row => row.Name)).IsEquivalentTo(["[0]", "[1]", "[2]", "[3]"], CollectionOrdering.Matching);
            await Assert.That(rows.Select(static row => row.Value!.Text)).ContainsOnly(static text => text.StartsWith("Line, ") && text.EndsWith(" mm"));
        }
    }

    [Test]
    [Arguments("[2]", new[] { "[2]" })]
    [Arguments("air", new[] { "[1]" })]
    [Arguments("Membrane", new[] { "[2]" })]
    public async Task SearchText_NumberOrValue_FindsItem(string searchText, string[] expectedNames, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, new List<string> { "Brick", "Air", "Membrane" }, itemCount: 3, cancellationToken);

        // Act
        await SearchAsync(window, searchText, cancellationToken);

        // Assert
        await Assert.That(GetItems(window).Select(static row => row.Name)).IsEquivalentTo(expectedNames);
    }

    [Test]
    [Arguments("Room 002", new[] { """["Room 002"]""" })]
    [Arguments("12.5", new[] { """["Room 001"]""" })]
    public async Task SearchText_KeyOrValueOfDictionary_FindsPair(string searchText, string[] expectedNames, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, new Dictionary<string, double> { ["Room 001"] = 12.5, ["Room 002"] = 4 }, itemCount: 2, cancellationToken);

        // Act
        await SearchAsync(window, searchText, cancellationToken);

        // Assert
        await Assert.That(GetItems(window).Select(static row => row.Name)).IsEquivalentTo(expectedNames);
    }

    [Test]
    public async Task Open_LinkInValue_OpensObjectWithItsName(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = desktop.Walls[0];
        var window = await OpenAsync(desktop, new List<object> { "Brick", wall.Object }, itemCount: 2, cancellationToken);

        // Act
        ((LinkValue)GetItems(window)[1].Value!).Command!.Execute(null);
        await window.WaitAsync(() => window.OpenedObject?.Element is not null, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.OpenedObject!.Element!.ElementId).IsEqualTo(wall.Id);
            await Assert.That(window.Inspector.Path[^1].Target.Name).IsEqualTo(wall.Name);
        }
    }

    [Test]
    public async Task Open_PairOfDictionary_ShowsKeyAndValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, new Dictionary<string, double> { ["Room 001"] = 12.5 }, itemCount: 1, cancellationToken);

        // Act
        GetItems(window)[0].OpenCommand.Execute(null);
        await window.WaitAsync(() => window.Inspector.Path.Count is 2, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That((window.GetMember("Key").Text, window.GetMember("Value").Text)).IsEqualTo(("Room 001", "12.5"));
    }

    private static async Task<MainWindow> OpenAsync(ConnectedDesktop desktop, object items, int itemCount, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, items);
        window.Resize(width: 1200, height: 3000);
        await window.WaitAsync(() => !window.IsReplacing && window.VisibleRows.OfType<ItemRow>().Count(static row => !row.IsUnread) == itemCount, cancellationToken);
        ConnectedDesktop.Settle();

        return window;
    }

    private static Task<MainWindow> OpenVariantsAsync(ConnectedDesktop desktop, IVariant variants, CancellationToken cancellationToken)
    {
        return OpenMemberAsync(desktop, new VariantOwner(variants), nameof(VariantOwner.Variants), cancellationToken);
    }

    private static async Task<MainWindow> OpenMemberAsync(ConnectedDesktop desktop, object owner, string memberName, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, owner);
        window.Resize(width: 1200, height: 3000);
        await window.WaitForMembersAsync(cancellationToken);
        window.Members.First(member => member.Member.Name == memberName).OpenCommand.Execute(null);
        await window.WaitAsync(() => !window.IsReplacing && window.Inspector.CurrentStep is ItemsStep { Rows: [ItemRow, ..] rows } && rows.All(static row => row is ItemRow { IsUnread: false }), cancellationToken);
        ConnectedDesktop.Settle();

        return window;
    }

    private static async Task SearchAsync(MainWindow window, string text, CancellationToken cancellationToken)
    {
        var step = window.Inspector.CurrentStep!;
        step.SearchText = text;
        await window.WaitAsync(() => !step.CanCancel, cancellationToken);
        ConnectedDesktop.Settle();
    }

    private static ItemRow[] GetItems(MainWindow window)
    {
        return [..window.Inspector.CurrentStep!.Rows.OfType<ItemRow>()];
    }

    private static (string Name, string Value)[] ReadRows(MainWindow window)
    {
        return [..GetItems(window).Select(static row => (row.Name, row.Value!.Text))];
    }

    private static string ReadVisibleTexts(MainWindow window, ItemRow row)
    {
        var container = window.RowList.FindVisible<ListBoxItem>().Single(container => container.DataContext == row);

        return string.Join(" ", container.FindVisible<TextBlock>().Select(static text => text.VisibleText));
    }

    private static Solid GetSolid(ConnectedDesktop desktop)
    {
        return desktop.Walls[0].Object[new Options()]!.OfType<Solid>().First();
    }
    /// <summary>
    ///     Represents an object with a set of variants that the emulated Revit doesn't have.
    /// </summary>
    private sealed class VariantOwner(IVariant variants)
    {
        public IVariant Variants => variants;
    }
}
