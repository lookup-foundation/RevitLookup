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
using Avalonia.Input;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Shares;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison.Shares;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ValueSummaryViewTests
{
    private const int ObjectCount = 40;

    [Test]
    public async Task Click_Share_OpensObjectsWithValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenListAsync(desktop, cancellationToken);
        var share = GetMember(window, "Orientation").Shares[1];

        // Act
        window.Click(window.FindListRow("Orientation").FindVisible<ValueSummaryView>().Single().FindVisible<Button>().ElementAt(1));
        await window.WaitForSetAsync(share.Values.ObjectCount, cancellationToken);
        var names = window.Inspector.Path.Select(step => step.Target.Name).ToArray();
        window.Press(PhysicalKey.Backspace);
        await window.WaitForSetAsync(ObjectCount, cancellationToken);

        // Assert
        await Assert.That(names).IsEquivalentTo([$"{ObjectCount} objects", $"Orientation: {share.Text}"], CollectionOrdering.Matching);
        await Assert.That(window.Inspector.Path).HasSingleItem();
    }

    [Test]
    public async Task Click_ShareWithControl_OpensNewWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenListAsync(desktop, cancellationToken);
        var share = GetMember(window, "Orientation").Shares[0];

        // Act
        window.Click(window.FindListRow("Orientation").FindVisible<ValueSummaryView>().Single().FindVisible<Button>().First(), RawInputModifiers.Control);
        await ConnectedDesktop.WaitAsync(() => desktop.Windows.Count == 2, cancellationToken);
        await desktop.Windows[1].WaitForSetAsync(share.Values.ObjectCount, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.Path).HasSingleItem();
    }

    [Test]
    public async Task Show_MemberWithOtherValueInEachObject_ShowsTheirCount(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenListAsync(desktop, cancellationToken);

        // Assert
        await Assert.That(GetMember(window, "UniqueId").Shares).IsEmpty();
        await Assert.That(GetMember(window, "UniqueId").Summary).IsEqualTo($"{ObjectCount} unique values");
    }

    [Test]
    public async Task Click_RestOfShares_OpensObjectsWithOtherValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls]);
        window.Resize(width: 1400, height: 900);
        await window.WaitForSetAsync(desktop.Walls.Count, cancellationToken);
        var mark = GetMember(window, "Mark");
        window.Comparison.SearchText = "Mark";
        await window.WaitAsync(() => window.Comparison.Rows.OfType<ComparedRow>().Count() < 5, cancellationToken);
        ConnectedDesktop.Settle();

        // Act
        window.Click(window.FindListRow("Mark").FindVisible<ValueSummaryView>().Single().FindVisible<Button>().Last());
        await window.WaitForSetAsync(mark.Shares[^1].Values.ObjectCount, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(mark.Shares.Select(share => share.IsRest)).IsEquivalentTo([false, true], CollectionOrdering.Matching);
            await Assert.That(mark.Shares.Sum(share => share.Values.ObjectCount)).IsEqualTo(desktop.Walls.Count);
            await Assert.That(window.Inspector.Path[^1].Target.Name).IsEqualTo($"Mark: {mark.Shares[^1].Text}");
        }
    }

    [Test]
    public async Task Show_AnyNumberOfShares_HaveSameWidth(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenListAsync(desktop, cancellationToken);
        var rows = window.Comparison.Rows.OfType<ComparedRow>().Select(row => row.Shares).Where(shares => shares.Count > 0).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rows.Select(shares => shares.Count).Distinct().Count()).IsGreaterThan(1);
            await Assert.That(rows.Select(shares => shares.Sum(share => share.Width) + (shares.Count - 1) * ShareSegment.Spacing).Distinct()).HasSingleItem();
        }
    }

    [Test]
    public async Task Show_MembersWithManySmallGroups_ShowsRangeAndCount(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls]);

        // Act
        await window.WaitForSetAsync(desktop.Walls.Count, cancellationToken);
        var area = GetMember(window, "Area");
        var type = GetMember(window, "WallType");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(area.Shares).IsEmpty();
            await Assert.That(area.Range).Contains(" m² – ");
            await Assert.That(area.Summary).EndsWith(" values");
            await Assert.That(type.Shares).IsEmpty();
            await Assert.That(type.Range).IsNull();
            await Assert.That(type.Summary).IsEqualTo(type.Distribution.CountText);
            await Assert.That(type.HeaderText).IsEqualTo(type.Distribution.CountText);
            await Assert.That(area.HeaderChart).IsNotNull();
        }
    }

    [Test]
    public async Task Arrange_SearchAndKind_FilterMembersOfSet(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenListAsync(desktop, cancellationToken);

        // Act
        window.Inspector.Options.SelectedKind = window.Inspector.Options.Kinds.Single(kind => kind.Name == "Methods");
        ConnectedDesktop.Settle();
        var kinds = window.Comparison.Rows.OfType<ComparedRow>().Select(row => row.Declaration.Kind).Distinct().ToArray();
        window.Inspector.Options.SelectedKind = window.Inspector.Options.Kinds[0];
        window.Comparison.SearchText = "orient";
        await window.WaitAsync(() => window.Comparison.Rows.OfType<ComparedRow>().Count() < 5, cancellationToken);

        // Assert
        await Assert.That(kinds).IsEquivalentTo([MemberKind.Method]);
        await Assert.That(window.Comparison.Rows.OfType<ComparedRow>().Select(row => row.Name)).Contains("Orientation");
    }

    [Test]
    [Arguments("ELEM_CATEGORY_PARAM", new[] { "Category" })]
    [Arguments("elem_category_param", new[] { "Category" })]
    [Arguments("ELEM_CATEGORY", new string[0])]
    public async Task SearchText_Identifier_FindsOnlyCompleteOne(string searchText, string[] expectedNames, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenListAsync(desktop, cancellationToken);

        // Act
        window.Comparison.SearchText = searchText;
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.Comparison.Rows.OfType<ComparedRow>().Select(static row => row.Name)).IsEquivalentTo(expectedNames);
    }

    [Test]
    public async Task SearchText_VisibleValue_FindsMembersThatShowIt(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenListAsync(desktop, cancellationToken);
        var member = window.Comparison.Rows.OfType<ComparedRow>().First(static row => row.Shares.Count > 0);
        var value = member.Shares[0].Values.Text;

        // Act
        window.Comparison.SearchText = value;
        ConnectedDesktop.Settle();

        // Assert
        var rows = window.Comparison.Rows.OfType<ComparedRow>().ToArray();
        await Assert.That(rows.Select(static row => row.Name)).Contains(member.Name);
        await Assert.That(rows).All(row => window.GetRowTexts(row.Name).Any(text => text.Contains(value, StringComparison.OrdinalIgnoreCase))).Because("each row shows the reason");
    }

    private static ComparedRow GetMember(MainWindow window, string name)
    {
        return window.Comparison.Rows.OfType<ComparedRow>().First(row => row.Name == name);
    }

    private static async Task<MainWindow> OpenListAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(ObjectCount)]);
        window.Resize(width: 1400, height: 900);
        await window.WaitForSetAsync(ObjectCount, cancellationToken);

        return window;
    }
}
