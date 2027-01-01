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
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Table.Columns;
using RevitLookup.Desktop.Windows;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison.Table.Columns;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ColumnListViewTests
{
    [Test]
    public async Task Click_FoundMember_AddsColumn(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(5)]);
        window.Resize(width: 1400, height: 900);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        await window.WaitForSetAsync(objectCount: 5, cancellationToken);
        window.Click(window.FindVisible<Button>().Single(button => AutomationProperties.GetName(button) == "Filter and sort"));
        var columnList = window.FindVisible<ColumnListView>().Single();
        var wasVisible = HasColumn(window);

        // Act
        columnList.FindVisible<TextBox>().Single().Text = "IsStackedWallMember";
        ConnectedDesktop.RunJobs();
        window.Click(columnList.FindVisible<CheckBox>().Single());

        // Assert
        await Assert.That(wasVisible).IsFalse();
        await Assert.That(HasColumn(window)).IsTrue();
        await Assert.That(window.Inspector.IsFilterChanged).IsTrue();
    }

    private static bool HasColumn(LookupWindow window)
    {
        return window.ObjectTable.Columns.OfType<MemberColumn>().Any(column => column.Member.Name == "IsStackedWallMember");
    }
}
