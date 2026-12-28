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
internal sealed class SharesViewTests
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
        window.Click(window.FindListRow("Orientation").FindVisible<SharesView>().Single().FindVisible<Button>().ElementAt(1));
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
        window.Click(window.FindListRow("Orientation").FindVisible<SharesView>().Single().FindVisible<Button>().First(), RawInputModifiers.Control);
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
