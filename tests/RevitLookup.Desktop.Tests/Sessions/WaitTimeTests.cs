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
using Avalonia.Headless;
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Geometry;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Reference;
using RevitLookup.Playground.Revit.Sessions;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sessions;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class WaitTimeTests
{
    private const string Reason = "Revit responds after the active tool or dialog closes.";

    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    [Arguments(0.9, Reason)]
    [Arguments(1, $"{Reason} Waiting time: 1 second.")]
    [Arguments(59.9, $"{Reason} Waiting time: 59 seconds.")]
    [Arguments(65, $"{Reason} Waiting time: 1 minute, 5 seconds.")]
    [Arguments(3725, $"{Reason} Waiting time: 1 hour, 2 minutes.")]
    public async Task Message_OpenDialog_ContainsTime(double seconds, string expectedMessage, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var waitTime = desktop.GetService<WaitTime>();

        // Act
        Report(desktop, WaitReason.DialogOpen);
        Advance(seconds);

        // Assert
        await Assert.That(waitTime.Message).IsEqualTo(expectedMessage);
    }

    [Test]
    public async Task Message_DialogOfCommand_ContinuesTime(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var waitTime = desktop.GetService<WaitTime>();

        // Act
        Report(desktop, WaitReason.CommandActive);
        Advance(3);
        Report(desktop, WaitReason.DialogOpen);
        Advance(4);

        // Assert
        await Assert.That(waitTime.Message).IsEqualTo($"{Reason} Waiting time: 7 seconds.");
    }

    [Test]
    public async Task Message_ScriptAfterCommand_NamesScript(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var waitTime = desktop.GetService<WaitTime>();
        Report(desktop, WaitReason.CommandActive);
        Advance(3);

        // Act
        Report(desktop, WaitReason.ScriptActive);

        // Assert
        await Assert.That(waitTime.Message).IsEqualTo("Revit responds after the active script ends. Waiting time: 3 seconds.");
    }

    [Test]
    public async Task Message_NextDialog_StartsTimeAgain(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var waitTime = desktop.GetService<WaitTime>();
        Report(desktop, WaitReason.DialogOpen);
        Advance(30);

        // Act
        Report(desktop, reason: null);
        Advance(30);
        var messageBetweenDialogs = waitTime.Message;
        Report(desktop, WaitReason.DialogOpen);
        Advance(2);

        // Assert
        await Assert.That(messageBetweenDialogs).IsEqualTo(Reason);
        await Assert.That(waitTime.Message).IsEqualTo($"{Reason} Waiting time: 2 seconds.");
    }

    [Test]
    public async Task Message_WindowDuringDialog_ContainsTime(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, prepare: static desktop => desktop.Addin.Revit.IsDialogOpen = true);

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await desktop.ReportWaitAsync(cancellationToken);
        await window.WaitAsync(() => window.Explorer.IsWaiting, cancellationToken);
        Advance(5);

        // Assert
        await Assert.That(window.FindVisible<InfoBar>().Select(static infoBar => infoBar.Message)).IsEquivalentTo(new string?[] { $"{Reason} Waiting time: 5 seconds." });
    }

    [Test]
    public async Task Message_SectionReference_ContainsTime(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Open(Section.Reference);
        await desktop.ReportWaitAsync(cancellationToken);
        await window.WaitAsync(() => window.Reference.IsWaiting, cancellationToken);
        Advance(5);

        // Assert
        await Assert.That(window.FindVisible<InfoBar>().Select(static infoBar => infoBar.Message)).IsEquivalentTo(new string?[] { $"{Reason} Waiting time: 5 seconds." });
    }

    [Test]
    public async Task Message_ShapeInRevit_ContainsTime(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Door);
        window.Resize(width: 1400, height: 860);
        await desktop.WaitForNextObjectAsync(window, _timeProvider, cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Click(window.ShowButton);
        await desktop.ReportWaitAsync(cancellationToken);
        Advance(5);

        // Assert
        await Assert.That(window.FindVisible<InfoBar>().Select(static infoBar => infoBar.Message)).IsEquivalentTo(new string?[] { $"{Reason} Waiting time: 5 seconds." });
    }

    [Test]
    [Arguments(WaitReason.DialogOpen)]
    [Arguments(WaitReason.CommandActive)]
    public async Task Scroll_RefreshDuringWaiting_ShowsPreviousValues(WaitReason reason, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var texts = window.Members.ToDictionary(static member => member.Key, static member => member.Text);
        var firstRows = window.VisibleRows;
        (desktop.Addin.Revit.IsDialogOpen, desktop.Addin.Revit.IsCommandActive) = (reason is WaitReason.DialogOpen, reason is WaitReason.CommandActive);

        // Act
        window.Press(PhysicalKey.F5);
        await desktop.ReportWaitAsync(cancellationToken);
        await window.WaitAsync(() => window.Inspector.IsWaiting, cancellationToken);
        Advance(TimeSpan.FromSeconds(30).TotalSeconds * 2);
        window.MouseWheel(window.GetPlace(window.RowList).Center, new Vector(0, -20));
        ConnectedDesktop.Settle();
        var visibleMembers = window.VisibleRows.OfType<MemberRow>().ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(visibleMembers).IsNotEmpty().And.All(member => !firstRows.Contains(member));
            await Assert.That(visibleMembers).All(member => member.Text == texts[member.Key]);
            await Assert.That(window.FindVisible<InfoBar>().Select(static infoBar => infoBar.Title)).IsEquivalentTo(new string?[] { "Waiting for Revit" });
            await Assert.That(window.RowList.FindVisible<Skeleton>()).IsEmpty();
        }
    }

    [Test]
    public async Task Press_EscapeBeforeReport_ShowsNoBar(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        await window.WaitAsync(() => desktop.Addin.IsWaiting(requestCount: 0) && !window.Explorer.LoadCommand.IsRunning, cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = true;
        window.Press(PhysicalKey.F5);
        await window.WaitAsync(() => desktop.Addin.IsWaiting(requestCount: 1), cancellationToken);

        // Act
        window.Press(PhysicalKey.Escape);
        await window.WaitAsync(() => !desktop.Addin.IsWaiting(requestCount: 1), cancellationToken);
        Advance(5);

        // Assert
        await Assert.That(desktop.GetService<RevitSession>().State.WaitReason).IsNull();
        await Assert.That(window.FindVisible<InfoBar>()).IsEmpty();
    }

    [Test]
    public async Task Press_EscapeDuringWaiting_PreservesValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var texts = window.Members.Select(static member => member.Text).ToArray();
        desktop.Addin.Revit.IsDialogOpen = true;
        window.Press(PhysicalKey.F5);
        await desktop.ReportWaitAsync(cancellationToken);
        await window.WaitAsync(() => window.Inspector.IsWaiting, cancellationToken);

        // Act
        window.Press(PhysicalKey.Escape);
        await window.WaitAsync(() => !window.Inspector.IsWaiting, cancellationToken);

        // Assert
        await Assert.That(window.FindVisible<InfoBar>()).IsEmpty();
        await Assert.That(window.Members.Select(static member => member.Text)).IsEquivalentTo(texts);
    }

    /// <summary>
    ///     Changes the reason in the last state of Revit as a notification of the add-in does.
    /// </summary>
    private static void Report(ConnectedDesktop desktop, WaitReason? reason)
    {
        var session = desktop.GetService<RevitSession>();
        session.Update(session.State with { WaitReason = reason });
        ConnectedDesktop.Settle();
    }

    private void Advance(double seconds)
    {
        _timeProvider.Advance(TimeSpan.FromSeconds(seconds));
        ConnectedDesktop.Settle();
    }
}
