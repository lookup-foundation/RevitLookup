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
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Desktop.Inspector.Members.Filters;
using RevitLookup.Desktop.Settings;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Members.Filters;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class MemberFilterViewTests
{
    [Test]
    public async Task Click_EachOptionAndReset_ChangesSettingsAndView(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var settings = desktop.GetService<SettingsFile<MemberListSettings>>();
        window.Click(window.FindVisible<Button>().Single(static button => button.Flyout is Flyout { Content: MemberFilterView }));
        var view = window.FindVisible<MemberFilterView>().Single();
        var optionsAtStart = ReadOptions();

        // Act
        window.Click(FindSegment("Sort by", index: 1));
        window.Click(FindSegment("Order", index: 1));
        foreach (var option in view.FindVisible<CheckBox>())
        {
            window.Click(option);
        }

        var (changedOptions, changedSettings) = (ReadOptions(), settings.Current);
        window.Click(FindReset()!);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(optionsAtStart).IsEquivalentTo([true, false, true, false, false, false, false, false, true], CollectionOrdering.Matching);
            await Assert.That(changedOptions).IsEquivalentTo(optionsAtStart.Select(static isSelected => !isSelected), CollectionOrdering.Matching);
            await Assert.That(changedSettings).IsEqualTo(new MemberListSettings
            {
                IsAlphabetical = true,
                IsReversed = true,
                HasFields = true,
                HasRootMembers = true,
                HasMethodsWithParameters = true,
                HasPrivateMembers = true,
                HasStaticMembers = false
            });
            await Assert.That(ReadOptions()).IsEquivalentTo(optionsAtStart, CollectionOrdering.Matching);
            await Assert.That(settings.Current).IsEqualTo(new MemberListSettings());
            await Assert.That(FindReset()).IsNull();
        }

        SegmentedItem FindSegment(string name, int index)
        {
            return view.FindVisible<Segmented>().Single(segmented => AutomationProperties.GetName(segmented) == name).FindVisible<SegmentedItem>().ElementAt(index);
        }

        Button? FindReset()
        {
            return view.FindVisible<Button>().SingleOrDefault(static button => button.Content is "Reset");
        }

        bool[] ReadOptions()
        {
            return [..view.FindVisible<SegmentedItem>().Select(static segment => segment.IsSelected), ..view.FindVisible<CheckBox>().Select(static option => option.IsChecked is true)];
        }
    }
}
