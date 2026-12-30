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
        await ChangeAsync(desktop, static revit => revit.IsDialogOpen = true, WaitReason.DialogOpen, cancellationToken);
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
        await ChangeAsync(desktop, static revit => revit.IsCommandActive = true, WaitReason.CommandActive, cancellationToken);
        Advance(3);
        await ChangeAsync(desktop, static revit => revit.IsDialogOpen = true, WaitReason.DialogOpen, cancellationToken);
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
        var session = desktop.GetService<RevitSession>();
        await ChangeAsync(desktop, static revit => revit.IsCommandActive = true, WaitReason.CommandActive, cancellationToken);
        Advance(3);

        // Act
        session.Update(session.State with { WaitReason = WaitReason.ScriptActive });
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(waitTime.Message).IsEqualTo("Revit responds after the active script ends. Waiting time: 3 seconds.");
    }

    [Test]
    public async Task Message_NextDialog_StartsTimeAgain(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var waitTime = desktop.GetService<WaitTime>();
        await ChangeAsync(desktop, static revit => revit.IsDialogOpen = true, WaitReason.DialogOpen, cancellationToken);
        Advance(30);

        // Act
        await ChangeAsync(desktop, static revit => revit.IsDialogOpen = false, expectedReason: null, cancellationToken);
        Advance(30);
        var messageBetweenDialogs = waitTime.Message;
        await ChangeAsync(desktop, static revit => revit.IsDialogOpen = true, WaitReason.DialogOpen, cancellationToken);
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
        await ChangeAsync(desktop, static revit => revit.IsDialogOpen = true, WaitReason.DialogOpen, cancellationToken);

        // Act
        window.Open(Section.Reference);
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
        await ChangeAsync(desktop, static revit => revit.IsDialogOpen = true, WaitReason.DialogOpen, cancellationToken);

        // Act
        window.Click(window.ShowButton);
        await window.WaitAsync(() => window.FindVisible<InfoBar>().Any(), cancellationToken);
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
        await ChangeAsync(desktop, revit => (revit.IsDialogOpen, revit.IsCommandActive) = (reason is WaitReason.DialogOpen, reason is WaitReason.CommandActive), reason, cancellationToken);

        // Act
        window.Press(PhysicalKey.F5);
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
    public async Task Press_EscapeDuringWaiting_PreservesValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var texts = window.Members.Select(static member => member.Text).ToArray();
        await ChangeAsync(desktop, static revit => revit.IsDialogOpen = true, WaitReason.DialogOpen, cancellationToken);
        window.Press(PhysicalKey.F5);
        await window.WaitAsync(() => window.Inspector.IsWaiting, cancellationToken);

        // Act
        window.Press(PhysicalKey.Escape);
        await window.WaitAsync(() => !window.Inspector.IsWaiting, cancellationToken);

        // Assert
        await Assert.That(window.FindVisible<InfoBar>()).IsEmpty();
        await Assert.That(window.Members.Select(static member => member.Text)).IsEquivalentTo(texts);
    }

    /// <summary>
    ///     Changes the state of Revit and waits until the window receives it.
    /// </summary>
    private static async Task ChangeAsync(ConnectedDesktop desktop, Action<EmulatedRevit> change, WaitReason? expectedReason, CancellationToken cancellationToken)
    {
        change(desktop.Addin.Revit);
        await ConnectedDesktop.WaitAsync(() => desktop.GetService<RevitSession>().State.WaitReason == expectedReason, cancellationToken);
        ConnectedDesktop.Settle();
    }

    private void Advance(double seconds)
    {
        _timeProvider.Advance(TimeSpan.FromSeconds(seconds));
        ConnectedDesktop.Settle();
    }
}
