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

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Rows;
using RevitLookup.Desktop.Windows;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Rows;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class StickyGroupTests
{
    [Test]
    [Arguments("Element")]
    [Arguments("HostObject")]
    [Arguments("Wall")]
    public async Task Scroll_MemberOfClass_ShowsItBelowNameOfClass(string className, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var member = FindGroup(window, className).Rows[1];

        // Act
        ScrollToTop(window, member);

        // Assert
        await Assert.That(FindNameAtTop(window)).IsEqualTo(className);
        await Assert.That(window.FindReadableRows()[0]).IsEqualTo(member);
    }

    [Test]
    public async Task Scroll_NextClass_PushesNameOfPreviousClass(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var (nextHeader, _) = FindGroup(window, "HostObject");
        ScrollToTop(window, nextHeader);

        // Act
        var rowHeight = window.FindListRow("HostObject").Bounds.Height;
        ((ScrollViewer)window.RowList.Scroll!).Offset -= new Vector(0, rowHeight / 4);
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(FindNameAtTop(window)).IsEqualTo("Element");
        await Assert.That(window.FindReadableRows()[0]).IsEqualTo(nextHeader);
    }

    [Test]
    public async Task Click_NameOfClassAtTop_CollapsesClassAndPreservesItsNameAtTop(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var (_, members) = FindGroup(window, "Element");
        ScrollToTop(window, members[members.Count / 2]);

        // Act
        window.Click(window.FindStickyHeader()!);

        // Assert
        await Assert.That(window.FindReadableRows()[0]).IsTypeOf<GroupRow>().And.Member(static group => group.Name, static name => name.IsEqualTo("Element")).And.Member(static group => group.IsExpanded, static isExpanded => isExpanded.IsFalse());
        await Assert.That(window.Inspector.CurrentStep!.Rows).DoesNotContain(members[0]);
    }

    [Test]
    [Arguments(PhysicalKey.PageDown)]
    [Arguments(PhysicalKey.PageUp)]
    public async Task PressPageKey_LongList_ShowsEachMember(PhysicalKey key, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        window.Select(window.Members[key is PhysicalKey.PageDown ? 0 : ^1].Name);
        var readRows = new HashSet<InspectorRow>(window.FindReadableRows());

        // Act
        for (var page = 1; page < window.Members.Count; page++)
        {
            window.Press(key);
            readRows.UnionWith(window.FindReadableRows());
        }

        // Assert
        await Assert.That(window.Members.Except(readRows).Select(static member => member.Name)).IsEmpty();
    }

    [Test]
    public async Task PressArrowUp_EachMember_ShowsSelectedRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var step = window.Inspector.CurrentStep!;
        window.Select(step.Rows[^1].Name);
        var coveredRows = new List<string>();

        // Act
        for (var index = 1; index < step.Rows.Count; index++)
        {
            window.Press(PhysicalKey.ArrowUp);

            if (!window.FindReadableRows().Contains(step.SelectedRow!))
            {
                coveredRows.Add(step.SelectedRow!.Name);
            }
        }

        // Assert
        await Assert.That(coveredRows).IsEmpty();
        await Assert.That(step.SelectedRow).IsEqualTo(step.Rows[0]);
    }

    private static async Task<LookupWindow> OpenWallAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Resize(1100, 500);

        return window;
    }

    private static (GroupRow Header, IReadOnlyList<InspectorRow> Rows) FindGroup(LookupWindow window, string name)
    {
        var rows = window.Inspector.CurrentStep!.Rows;
        var header = rows.OfType<GroupRow>().Single(group => group.Name == name);

        return (header, rows.SkipWhile(row => row != header).Skip(1).TakeWhile(static row => row is MemberRow).ToArray());
    }

    private static string? FindNameAtTop(LookupWindow window)
    {
        return (window.FindStickyHeader()?.Content as GroupRow)?.Name;
    }

    private static void ScrollToTop(LookupWindow window, InspectorRow row)
    {
        window.RowList.ScrollIntoView(window.Inspector.CurrentStep!.Rows[^1]);
        ConnectedDesktop.RunJobs();
        window.RowList.ScrollIntoView(row);
        ConnectedDesktop.RunJobs();
    }
}
