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
using Avalonia.Controls;
using LookupEngine.Abstractions.Decomposition;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Windows;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ItemIconTests
{
    [Test]
    public async Task Show_ItemsBesideMembers_ShowsIconOfItem(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, new List<string> { "Brick", "Air" });
        window.Resize(width: 1200, height: 3000);

        // Act
        await WaitForItemsAsync(window, itemCount: 2, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.CurrentStep).IsTypeOf<MembersStep>();
        await Assert.That(ReadItemIcons(window)).IsEquivalentTo(Enumerable.Repeat(("Item", FindSymbol(ItemKind.Item)), 2));
    }

    [Test]
    public async Task Show_VariantsBesideMembers_ShowsIconOfVariant(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, Variants.Values<string>(2).Add("Brick", "Core").Add("Air", "Finish"));
        window.Resize(width: 1200, height: 3000);

        // Act
        await WaitForItemsAsync(window, itemCount: 2, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.CurrentStep).IsTypeOf<MembersStep>();
        await Assert.That(ReadItemIcons(window)).IsEquivalentTo(Enumerable.Repeat(("Variant", FindSymbol(ItemKind.Variant)), 2));
    }

    [Test]
    [Arguments("GetMaterialIds", ItemKind.Item, "2 items")]
    [Arguments("BoundingBox", ItemKind.Variant, "2 variants")]
    public async Task Open_CollectionOfMember_ShowsIconAndNounOfItsRows(string memberName, ItemKind expectedKind, string expectedCountText, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var row = window.Members.First(member => member.Member.Name == memberName);

        // Act
        row.OpenCommand.Execute(null);
        await WaitForItemsAsync(window, itemCount: 2, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.CurrentStep).IsTypeOf<ItemsStep>();
        await Assert.That(ReadItemIcons(window)).IsEquivalentTo(Enumerable.Repeat((expectedKind.ToString(), FindSymbol(expectedKind)), 2));
        await Assert.That(window.Inspector.CurrentStep!.CountText).IsEqualTo(expectedCountText);
    }

    [Test]
    public async Task Open_VariantsOfSet_ShowsIconOfVariant(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Walls.Take(3).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, walls);
        await window.WaitForSetAsync(walls.Length, cancellationToken);

        // Act
        window.GetComparedRow("BoundingBox()").OpenCommand.Execute(null);
        await WaitForItemsAsync(window, itemCount: 6, cancellationToken);

        // Assert
        await Assert.That(ReadItemIcons(window)).IsEquivalentTo(Enumerable.Repeat(("Variant", FindSymbol(ItemKind.Variant)), 6));
    }

    [Test]
    public async Task Convert_ItemAndVariant_DifferFromIconsOfMembers()
    {
        // Arrange
        var members = Enum.GetValues<MemberKind>().SelectMany(static IEnumerable<MemberAttribute[]> (_) => [[], [MemberAttribute.Static], [MemberAttribute.Private]], static (kind, attributes) => new InspectedMember
        {
            Kind = kind,
            Name = "Name",
            DeclaringType = "Type",
            ReturnType = "Type",
            CanWrite = false,
            State = MemberState.Pending,
            Attributes = attributes
        });

        // Act
        var memberSymbols = members.Select(static member => MemberIcons.MemberSymbol.Convert(member, typeof(Symbol), parameter: null, CultureInfo.InvariantCulture)).Append(MemberIcons.KindSymbol.Convert(value: null, typeof(Symbol), parameter: null, CultureInfo.InvariantCulture)).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(FindSymbol(ItemKind.Item)).IsNotEqualTo(FindSymbol(ItemKind.Variant));
            await Assert.That(memberSymbols).DoesNotContain(FindSymbol(ItemKind.Item)).And.DoesNotContain(FindSymbol(ItemKind.Variant));
        }
    }

    private static Symbol FindSymbol(ItemKind kind)
    {
        return (Symbol)ItemIcons.ItemSymbol.Convert(kind, typeof(Symbol), parameter: null, CultureInfo.InvariantCulture)!;
    }

    private static async Task WaitForItemsAsync(MainWindow window, int itemCount, CancellationToken cancellationToken)
    {
        await window.WaitAsync(() => !window.IsReplacing && window.VisibleRows.OfType<ItemRow>().Count(static row => row.Item is not null) == itemCount, cancellationToken);
        ConnectedDesktop.Settle();
    }

    private static (string Name, Symbol Symbol)[] ReadItemIcons(MainWindow window)
    {
        return [..window.RowList.FindVisible<ListBoxItem>().Where(static container => container.DataContext is ItemRow).Select(static container => container.FindVisible<SymbolIcon>().First()).Select(static icon => ((string)ToolTip.GetTip(icon)!, icon.Symbol))];
    }
}
