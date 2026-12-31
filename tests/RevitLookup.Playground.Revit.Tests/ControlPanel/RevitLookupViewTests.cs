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

using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Playground.Revit.ControlPanel;
using RevitLookup.Playground.Revit.Desktop;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Revit.Tests.ControlPanel;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class RevitLookupViewTests : IAsyncDisposable
{
    private readonly TestEmulator _emulator = new();

    private DesktopSession Session => _emulator.Session;

    private RevitLookupViewModel ViewModel => _emulator.GetService<RevitLookupViewModel>();

    private ControlPanelWindow Window => _emulator.GetService<ControlPanelWindow>();

    public ValueTask DisposeAsync()
    {
        return _emulator.DisposeAsync();
    }

    [Test]
    public async Task ObjectToPick_OtherObject_ChangesCard()
    {
        // Arrange
        Window.ShowTab("RevitLookup");

        // Act
        Window.Choose("Object to pick", "Linked Element");
        var card = Window.FindVisible<SettingsCard>().Single(static card => card.Header is "Pick Linked Element");
        Window.Close();

        // Assert
        await Assert.That(card.Description).IsEqualTo("Select a linked element to see its properties and methods");
        await Assert.That(card.HeaderIcon).IsTypeOf<SymbolIcon>().And.Member(static icon => icon.Symbol, static symbol => symbol.IsEqualTo(Symbol.Link));
    }

    [Test]
    public async Task OpenRevitLookup_Click_ShowsProcessUntilCrash(CancellationToken cancellationToken)
    {
        // Arrange
        Window.ShowTab("RevitLookup");
        var stateBefore = Window.Header.State;
        var crashButton = Window.FindButton("Crash");
        var canCrashBefore = crashButton.IsEffectivelyEnabled;

        // Act
        Window.ClickButton("Open RevitLookup");
        await Window.WaitAsync(() => ViewModel.ProcessId is not null, cancellationToken);
        var textOfRunningProcess = Window.FindVisible<SelectableTextBlock>().Single().Text;
        var processId = Session.ProcessId;
        var state = Window.Header.State;
        var canCrash = crashButton.IsEffectivelyEnabled;
        Window.Click(crashButton);
        await Window.WaitAsync(() => ViewModel.ProcessId is null, cancellationToken);
        var textAfterCrash = Window.FindVisible<SelectableTextBlock>().Single().Text;
        var stateAfterCrash = Window.Header.State;
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(canCrashBefore).IsFalse();
            await Assert.That(canCrash).IsTrue();
            await Assert.That((stateBefore, state, stateAfterCrash)).IsEqualTo(("Not running", "Running", "Not running"));
            await Assert.That(textOfRunningProcess).IsEqualTo($"{processId}");
            await Assert.That(textAfterCrash).IsEqualTo("Not running");
            await Assert.That(ViewModel.HasFailed).IsFalse();
        }
    }

    [Test]
    public async Task Show_ProcessEnds_ShowsNotRunning(CancellationToken cancellationToken)
    {
        // Arrange
        Window.ShowTab("RevitLookup");
        Window.ClickButton("Open RevitLookup");
        await Window.WaitAsync(() => Window.Header.State is "Running", cancellationToken);
        using var process = Process.GetProcessById(Session.ProcessId!.Value);

        // Act
        process.Kill();

        // Assert
        await Window.WaitAsync(() => Window.Header.State is "Not running", cancellationToken);
        await Assert.That(Window.FindVisible<SelectableTextBlock>().Single().Text).IsEqualTo("Not running");
        Window.Close();
    }

    [Test]
    [Arguments("Inspect Selection", "Autodesk.Revit.DB.Wall")]
    [Arguments("Inspect Active View", "Autodesk.Revit.DB.ViewPlan")]
    [Arguments("Inspect Document", "Autodesk.Revit.DB.Document")]
    public async Task InspectRow_Click_OpensObject(string rowName, string expectedType, CancellationToken cancellationToken)
    {
        // Arrange
        var requests = ObserveRequests();
        Window.ShowTab("Documents");
        Window.Choose("Selection", "Wall");
        Window.OpenTab("RevitLookup");

        // Act
        Window.Click(Window.Find<SettingsCard>(rowName));
        await Window.WaitAsync(() => requests.Count > 0, cancellationToken);
        var openedObjects = await requests.Single().Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = requests.Single().ObjectIds }, cancellationToken);
        Window.Close();

        // Assert
        await Assert.That(openedObjects.Objects.Single().Type).IsEqualTo(expectedType);
    }

    [Test]
    public async Task InspectSelection_EnterKeyWithoutSelection_OpensActiveView(CancellationToken cancellationToken)
    {
        // Arrange
        var requests = ObserveRequests();
        Window.ShowTab("RevitLookup");

        // Act
        Window.Find<SettingsCard>("Inspect Selection").Focus();
        Window.Press(PhysicalKey.Enter);
        await Window.WaitAsync(() => requests.Count > 0, cancellationToken);
        var openedObjects = await requests.Single().Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = requests.Single().ObjectIds }, cancellationToken);
        Window.Close();

        // Assert
        await Assert.That(openedObjects.Objects.Single().Type).IsEqualTo("Autodesk.Revit.DB.ViewPlan");
    }

    [Test]
    [Arguments("Face", "Autodesk.Revit.DB.PlanarFace")]
    [Arguments("Linked Element", "Autodesk.Revit.DB.Wall")]
    public async Task Pick_Click_OpensObjectOfSelectedKind(string objectName, string expectedType, CancellationToken cancellationToken)
    {
        // Arrange
        var requests = ObserveRequests();
        Window.ShowTab("RevitLookup");

        // Act
        Window.Choose("Object to pick", objectName);
        Window.ClickButton("Pick");
        await Window.WaitAsync(() => requests.Count > 0, cancellationToken);
        var pickedObjects = await requests.Single().Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = requests.Single().ObjectIds }, cancellationToken);
        Window.Close();

        // Assert
        await Assert.That(pickedObjects.Objects.Single().Type).IsEqualTo(expectedType);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InspectSampleObject_Click_OpensFirstSample(bool isDocumentOpen, CancellationToken cancellationToken)
    {
        // Arrange
        if (!isDocumentOpen)
        {
            Session.Addin.Revit.CloseDocument(Session.Addin.Revit.Session.ActiveDocument!);
        }

        var requests = ObserveRequests();
        Window.ShowTab("RevitLookup");

        // Act
        Window.Click(Window.Find<SettingsCard>("Inspect Sample Object"));
        await Window.WaitAsync(() => requests.Count > 0, cancellationToken);
        var sample = await requests.Single().Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = requests.Single().ObjectIds }, cancellationToken);
        Window.Close();

        // Assert
        await Assert.That(sample.Objects.Single().Path).IsEqualTo("Samples[\"Sample 1\"]");
    }

    [Test]
    public async Task Crash_ThirdTime_ShowsMessage(CancellationToken cancellationToken)
    {
        // Arrange
        Window.ShowTab("RevitLookup");

        // Act
        for (var crash = 0; crash < 3; crash++)
        {
            await ViewModel.OpenWindowCommand.ExecuteAsync(null);
            await ViewModel.CrashWindowCommand.ExecuteAsync(null);
        }

        await Window.WaitAsync(() => ViewModel.HasFailed, cancellationToken);
        var message = Window.FindVisible<InfoBar>().Single();
        Window.Close();

        // Assert
        await Assert.That(message.Title).IsEqualTo("RevitLookup failed");
        await Assert.That(message.Message).Contains("The window process ended unexpectedly.");
    }

    /// <summary>
    ///     Records the objects that the next window process opens.
    /// </summary>
    private List<(IInspection Inspection, IReadOnlyList<string> ObjectIds)> ObserveRequests()
    {
        var requests = new List<(IInspection, IReadOnlyList<string>)>();
        Session.Addin.WindowConnected += (_, contracts) => contracts.Session.WindowRequested += (_, request) => requests.Add((contracts.Inspection!, request.ObjectIds));

        return requests;
    }
}
