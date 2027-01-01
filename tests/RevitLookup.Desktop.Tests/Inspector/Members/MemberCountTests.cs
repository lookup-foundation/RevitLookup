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
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Editing;
using RevitLookup.Playground.Revit.Model.Sessions;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Members;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class MemberCountTests
{
    private const int SetSize = 3;

    [Test]
    public async Task Press_EscapeBeforeFirstResponse_ShowsNoNumberUntilTryAgain(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var window = await desktop.RequestWindowAsync(cancellationToken);
        desktop.OnNextObjectsOpened(() => desktop.Addin.Revit.IsDialogOpen = true);
        desktop.Addin.Selection.Select([.. desktop.Walls.Take(SetSize)]);
        await desktop.ReportWaitAsync(cancellationToken);
        await window.WaitAsync(() => window.Inspector is { IsWaiting: true, CurrentStep: ComparisonStep }, cancellationToken);
        var countDuringReading = GetCountText(window);

        // Act
        window.Press(PhysicalKey.Escape);
        await WaitForMessageAsync(window, cancellationToken);
        var countDuringMessage = GetCountText(window);
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitAsync(() => !window.FindVisible<InfoBar>().Any(), cancellationToken);
        ConnectedDesktop.RunJobs();
        await TryAgainAsync(window, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(countDuringReading).IsNull();
            await Assert.That(countDuringMessage).IsNull();
            await Assert.That(GetCountText(window)).IsEqualTo(GetMemberCount(window));
        }
    }

    [Test]
    [Arguments(1)]
    [Arguments(SetSize)]
    public async Task Refresh_DeletedObjects_ShowsNoNumberUntilUndo(int objectCount, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, objectCount, cancellationToken);
        var previousCount = GetCountText(window);

        // Act
        ModelCommands.Delete(desktop.Addin.Revit, [.. desktop.Walls.Take(objectCount)]);
        window.Press(PhysicalKey.F5);
        await WaitForMessageAsync(window, cancellationToken);
        var countDuringMessage = GetCountText(window);
        desktop.Addin.Revit.Undo();
        await TryAgainAsync(window, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(previousCount).IsEqualTo(GetMemberCount(window));
            await Assert.That(countDuringMessage).IsNull();
            await Assert.That(GetCountText(window)).IsEqualTo(previousCount);
        }
    }

    [Test]
    [Arguments(1)]
    [Arguments(SetSize)]
    public async Task Refresh_ClosedDocument_ShowsNoNumber(int objectCount, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, objectCount, cancellationToken);

        // Act
        desktop.Addin.Revit.OpenDocument(ModelSize.Empty);
        desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.Documents[0]);
        window.Press(PhysicalKey.F5);
        await WaitForMessageAsync(window, cancellationToken);

        // Assert
        await Assert.That(GetCountText(window)).IsNull();
    }

    [Test]
    [Arguments(1)]
    [Arguments(SetSize)]
    public async Task Open_ObjectsThatRevitCannotRead_ShowsNoNumberUntilTryAgain(int objectCount, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[^1]);
        await window.WaitForMembersAsync(cancellationToken);
        desktop.Addin.Revit.Settings = new EmulatorSettings { ShouldFailReading = true };

        // Act
        await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(objectCount)]);
        await WaitForMessageAsync(window, cancellationToken);
        var countDuringMessage = GetCountText(window);
        desktop.Addin.Revit.Settings = new EmulatorSettings();
        await TryAgainAsync(window, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(countDuringMessage).IsNull().Because("the number belongs to the previous object");
            await Assert.That(GetCountText(window)).IsEqualTo(GetMemberCount(window));
        }
    }

    private static async Task<LookupWindow> OpenAsync(ConnectedDesktop desktop, int objectCount, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(objectCount)]);
        await WaitForListAsync(window, cancellationToken);

        return window;
    }

    private static async Task TryAgainAsync(LookupWindow window, CancellationToken cancellationToken)
    {
        window.Click(window.FindVisible<EmptyState>().Single().FindVisible<Button>().Single());
        await WaitForListAsync(window, cancellationToken);
    }

    private static async Task WaitForListAsync(LookupWindow window, CancellationToken cancellationToken)
    {
        await window.WaitAsync(() => window.Inspector.CurrentStep is { Failure: null, IsLoading: false, Rows.Count: > 0 } and not ComparisonStep { IsReading: true }, cancellationToken);
        ConnectedDesktop.RunJobs();
    }

    private static async Task WaitForMessageAsync(LookupWindow window, CancellationToken cancellationToken)
    {
        await window.WaitAsync(() => window.Inspector.CurrentStep!.Failure is not null, cancellationToken);
        ConnectedDesktop.RunJobs();
    }

    private static string? GetCountText(LookupWindow window)
    {
        return window.FindVisible<ComboBox>().Single().FindVisible<TextBlock>().Single(static textBlock => textBlock.Classes.Contains("secondary")).VisibleText;
    }

    private static string GetMemberCount(LookupWindow window)
    {
        return $"{window.Inspector.CurrentStep!.Rows.Count(static row => row is MemberRowBase)}";
    }
}
