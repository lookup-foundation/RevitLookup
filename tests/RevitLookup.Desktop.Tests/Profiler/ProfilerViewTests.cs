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
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Profiler;
using RevitLookup.Desktop.Tests.Events;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using RevitLookup.Desktop.Workspace;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Profiler;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ProfilerViewTests
{
    [Test]
    public async Task Show_OpenObject_SortsEvaluatedMembersByTime(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var evaluatedMembers = window.Members.Where(member => member.Member.ComputationMilliseconds is not null).ToArray();

        // Act
        var profiler = OpenProfiler(window);

        // Assert
        var slowestMember = evaluatedMembers.MaxBy(member => member.Member.ComputationMilliseconds)!;

        using (Assert.Multiple())
        {
            await Assert.That(profiler.Members.Select(member => member.Row)).IsEquivalentTo(evaluatedMembers);
            await Assert.That(profiler.Members.Select(member => member.Milliseconds)).IsInDescendingOrder();
            await Assert.That(profiler.Members[0].Row).IsEqualTo(slowestMember);
            await Assert.That(profiler.Members[0].SlowestFraction).IsEqualTo(1);
            await Assert.That(profiler.Members.Sum(member => member.TotalFraction)).IsBetween(0.999, 1.001);
            await Assert.That(profiler.Members[0].AllocatedBytes).IsEqualTo(slowestMember.Member.AllocatedBytes);
            await Assert.That(window.BottomTable.FindVisible<ProgressBar>().Max(bar => bar.Value)).IsEqualTo(1);
        }
    }

    [Test]
    public async Task Show_EvaluatedMembers_SendsNoRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var readCount = desktop.Requests!.Count("inspection/read");
        var evaluationCount = desktop.Requests.Count("inspection/evaluate");

        // Act
        var profiler = OpenProfiler(window);
        window.Resize(width: 1000, height: 900);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(profiler.Members).IsNotEmpty();
            await Assert.That(readCount).IsGreaterThan(0);
            await Assert.That(desktop.Requests.Count("inspection/read")).IsEqualTo(readCount);
            await Assert.That(desktop.Requests.Count("inspection/evaluate")).IsEqualTo(evaluationCount);
        }
    }

    [Test]
    public async Task Click_MemberHiddenByFilter_SelectsItInList(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = OpenProfiler(window);
        window.Inspector.CurrentStep!.SearchText = "Flipped";
        ConnectedDesktop.Settle();
        var member = profiler.Members.First(member => member.Name is not "Flipped");

        // Act
        window.ClickTableRow(member);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Inspector.CurrentStep!.SelectedRow).IsEqualTo(member.Row);
            await Assert.That(window.VisibleRows).Contains(member.Row);
            await Assert.That(window.Inspector.CurrentStep).IsTypeOf<MembersStep>();
        }
    }

    [Test]
    public async Task Show_OtherObject_ReplacesMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = OpenProfiler(window);
        var level = desktop.Addin.Revit.Session.Document!.GetElements("Levels")[0];

        // Act
        desktop.Addin.Selection.Select([level]);
        await window.WaitAsync(() => window.OpenedObject?.Element?.ElementId == level.Id, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(profiler.Members.Select(member => member.Row)).IsEquivalentTo(window.Members.Where(member => member.Member.ComputationMilliseconds is not null));
    }

    [Test]
    public async Task Show_NoObject_ShowsEmptyState(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        OpenProfiler(window);

        // Assert
        await Assert.That(window.FindVisible<ProfilerView>().Single().FindVisible<EmptyState>().Single().Header).IsEqualTo("No evaluated members");
    }

    private static async Task<MainWindow> OpenWallAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Addin.Revit.Session.Document!.GetElements("Walls")[0]);
        await window.WaitForMembersAsync(cancellationToken);

        return window;
    }

    private static ProfilerViewModel OpenProfiler(MainWindow window)
    {
        window.BottomPanel.OpenTab = BottomPanelTab.Profiler;
        ConnectedDesktop.Settle();

        return (ProfilerViewModel)window.FindVisible<ProfilerView>().Single().DataContext!;
    }
}
