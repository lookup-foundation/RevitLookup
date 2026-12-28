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
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Desktop.Inspector.Members;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Members;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class MemberKindTests
{
    [Test]
    public async Task IsDropDownOpen_ListOfKinds_ShowsKindsOfCSharpWithIcons(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var list = window.FindVisible<ComboBox>().Single();
        var iconsOfClosedList = GetIcons(list).ToArray();

        // Act
        list.IsDropDownOpen = true;
        ConnectedDesktop.Settle();

        // Assert
        var items = window.FindVisible<ComboBoxItem>().ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(iconsOfClosedList).IsEmpty();
            await Assert.That(items.Select(static item => ((MemberKindFilter)item.DataContext!).Name)).IsEquivalentTo(["All members", "Properties", "Methods", "Events", "Extensions"], CollectionOrdering.Matching);
            await Assert.That(items).All(static item => GetIcons(item).Count() == 1);
            await Assert.That(items.SelectMany(GetIcons).Select(static icon => icon.Symbol).Distinct()).Count().IsEqualTo(items.Length);
        }
    }

    private static IEnumerable<SymbolIcon> GetIcons(Control control)
    {
        return control.FindVisible<SymbolIcon>().Where(static icon => icon.FindAncestorOfType<Panel>() is { } panel && panel.Classes.Contains("kind"));
    }
}
