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
using RevitLookup.Contracts.Selection;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Tests.Sections.Reference;
using RevitLookup.Testing.Timing;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Windows;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class DocumentWindowTests
{
    [Test]
    public async Task Show_CommandInSecondDocument_OpensItsWindowBesideFirst(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = desktop.Addin.Revit.Session.Documents[0].Walls[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitForObjectAsync(cancellationToken);
        window.Position = new PixelPoint(100, 50);
        var project = await desktop.OpenDocumentAsync(cancellationToken);
        await desktop.ActivateDocumentAsync(project, cancellationToken);

        // Act
        var projectWindow = await desktop.RequestWindowAsync(cancellationToken, project.GetElements("Levels")[0]);
        await projectWindow.WaitForObjectAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(desktop.Windows).IsEquivalentTo([window, projectWindow], CollectionOrdering.Matching);
            await Assert.That(projectWindow.Position).IsEqualTo(new PixelPoint(132, 82));
            await Assert.That(projectWindow.ViewModel.Document.Id).IsEqualTo(project.Id);
            await Assert.That(projectWindow.SelectedElementIds).IsEquivalentTo(new long?[] { project.GetElements("Levels")[0].Id });
            await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { wall.Id });
        }
    }

    [Test]
    public async Task Show_CommandInFirstDocumentAgain_OpensObjectInItsWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.Documents[0];
        var (window, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        var projectObjectIds = projectWindow.Explorer.ObjectPath.ObjectIds;
        window.Explorer.SelectionTracker.IsFollowing = false;
        await desktop.ActivateDocumentAsync(document, cancellationToken);
        window.WindowState = WindowState.Minimized;
        var isWindowActivated = false;
        window.Activated += (_, _) => isWindowActivated = true;

        // Act
        await desktop.RequestWindowAsync(cancellationToken, document.Walls[1]);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(desktop.Windows).Count().IsEqualTo(2);
            await Assert.That(isWindowActivated).IsTrue();
            await Assert.That(window.WindowState).IsEqualTo(WindowState.Normal);
            await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { document.Walls[1].Id }).Because("a command opens its object also in a window that ignores the selection");
            await Assert.That(projectWindow.Explorer.ObjectPath.ObjectIds).IsSameReferenceAs(projectObjectIds);
        }
    }

    [Test]
    public async Task Show_TwoRequestsInRow_OpenOneWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        await desktop.RequestWindowAsync(cancellationToken);
        var project = await desktop.OpenDocumentAsync(cancellationToken);

        // Act
        desktop.RequestWindow(project.Id);
        desktop.RequestWindow(project.Id);
        await Polling.WaitUntilAsync(() => desktop.CompletedRequestCount == 3, cancellationToken);

        // Assert
        await Assert.That(desktop.Windows.Select(static window => window.ViewModel.Document.Id!)).IsEquivalentTo([desktop.Addin.Revit.Session.Documents[0].Id, project.Id]);
    }

    [Test]
    public async Task Show_DocumentThatStateDoesNotContain_ShowsSameWindowAgain(CancellationToken cancellationToken)
    {
        // Arrange
        const string documentId = "d:99";
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        await desktop.ShowWindowAsync(documentId, cancellationToken);
        await desktop.OpenDocumentAsync(cancellationToken);
        await desktop.ShowWindowAsync(documentId, cancellationToken);

        // Assert
        var window = await Assert.That(desktop.Windows).HasSingleItem();
        await Assert.That(window.ViewModel.Document.Id).IsEqualTo(documentId);
        await Assert.That(window.Title).IsEqualTo("Revit 2027 - RevitLookup");
    }

    [Test]
    public async Task Show_DocumentClosesBeforeRequest_ShowsWindowOfActiveDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var project = await desktop.OpenDocumentAsync(cancellationToken);
        await desktop.CloseDocumentAsync(project, cancellationToken);

        // Act
        await desktop.ShowWindowAsync(project.Id, cancellationToken);
        await desktop.ShowWindowAsync(project.Id, cancellationToken);

        // Assert
        var window = await Assert.That(desktop.Windows).HasSingleItem();
        await Assert.That(window.ViewModel.Document.Id).IsEqualTo(desktop.Addin.Revit.Session.Documents[0].Id);
    }

    [Test]
    public async Task Show_NeighborIsMinimized_PlacesWindowBesideVisibleOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Position = new PixelPoint(100, 50);
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        desktop.Windows[1].Activate();
        desktop.Windows[1].WindowState = WindowState.Minimized;
        await desktop.ActivateDocumentAsync(await desktop.OpenDocumentAsync(cancellationToken), cancellationToken);

        // Act
        var projectWindow = await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        await Assert.That(projectWindow.Position).IsEqualTo(new PixelPoint(132, 82));
    }

    [Test]
    public async Task Show_NoDocument_ShowsWindowThatWasActiveLast(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        var pinnedWindow = desktop.Windows[1];
        var pinnedObjectIds = pinnedWindow.Explorer.ObjectPath.ObjectIds;
        await desktop.CloseDocumentAsync(desktop.Addin.Revit.Session.Documents[0], cancellationToken);
        var activatedWindows = new List<Window>();
        window.Activated += (_, _) => activatedWindows.Add(window);
        pinnedWindow.Activated += (_, _) => activatedWindows.Add(pinnedWindow);
        window.Activate();
        pinnedWindow.Activate();
        ConnectedDesktop.RunJobs();
        activatedWindows.Clear();

        // Act
        await desktop.ShowWindowAsync(documentId: null, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(desktop.Windows).Count().IsEqualTo(2);
            await Assert.That(activatedWindows).DoesNotContain(window);
            await Assert.That(pinnedWindow.Explorer.ObjectPath.ObjectIds).IsSameReferenceAs(pinnedObjectIds);
        }
    }

    [Test]
    public async Task Show_NoDocumentAndClosedWindow_ShowsClosedWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        await desktop.CloseDocumentAsync(desktop.Addin.Revit.Session.Documents[0], cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Modules);
        window.Close();

        // Act
        await desktop.ShowWindowAsync(documentId: null, cancellationToken);

        // Assert
        await Assert.That(desktop.Windows).HasSingleItem();
        await Assert.That(window.ViewModel.Section).IsEqualTo(Section.Modules);
    }

    [Test]
    public async Task UpdateDocuments_DocumentIsActivated_ChangesNoWindowWithDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = desktop.Addin.Revit.Session.Documents[0].Walls[0];
        var window = await desktop.RequestWindowAsync(cancellationToken);
        desktop.Select(wall);
        await window.WaitAsync(() => window.SelectedElementIds.SequenceEqual([wall.Id]), cancellationToken);
        var objectIds = window.Explorer.ObjectPath.ObjectIds;
        var openSelectionTask = window.Explorer.SelectionTracker.OpenSelectionTask;

        // Act
        var project = await desktop.OpenDocumentAsync(cancellationToken);
        await desktop.ActivateDocumentAsync(project, cancellationToken);
        await desktop.ActivateDocumentAsync(wall.Document, cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(desktop.Windows).HasSingleItem();
            await Assert.That(window.ViewModel.Document.Id).IsEqualTo(wall.Document.Id);
            await Assert.That(window.Explorer.ObjectPath.ObjectIds).IsSameReferenceAs(objectIds);
            await Assert.That(window.Explorer.SelectionTracker.OpenSelectionTask == openSelectionTask).IsTrue().Because("the section opens a selection once");
        }
    }

    [Test]
    public async Task UpdateDocuments_WindowWithoutDocument_ReceivesOpenedDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.Documents[0]));
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        var project = await desktop.OpenDocumentAsync(cancellationToken);
        var documentId = window.ViewModel.Document.Id;
        await desktop.ShowWindowAsync(project.Id, cancellationToken);

        // Assert
        await Assert.That(documentId).IsEqualTo(project.Id);
        await Assert.That(desktop.Windows).HasSingleItem();
    }

    [Test]
    public async Task UpdateDocuments_DocumentCloses_SeparatesVisibleWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.Documents[0];
        var (window, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);

        // Act
        await desktop.CloseDocumentAsync(document, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.IsVisible).IsTrue();
            await Assert.That(window.ViewModel.Document.Id).IsNull().Because("the active document has its own window");
            await Assert.That(window.Title).IsEqualTo("Revit 2027 - RevitLookup");
            await Assert.That(projectWindow.ViewModel.Document.Id).IsNotNull();
        }
    }

    [Test]
    public async Task UpdateDocuments_DocumentOfHiddenWindowCloses_OpensNewWindowAtNextRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var isWindowClosed = false;
        window.Closed += (_, _) => isWindowClosed = true;
        window.Close();
        var isWindowClosedByPerson = isWindowClosed;

        // Act
        await desktop.CloseDocumentAsync(desktop.Addin.Revit.Session.Documents[0], cancellationToken);
        var nextWindow = await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isWindowClosedByPerson).IsFalse();
            await Assert.That(isWindowClosed).IsTrue();
            await Assert.That(nextWindow).IsNotSameReferenceAs(window);
        }
    }

    [Test]
    public async Task UpdateDocuments_ActiveDocumentHasHiddenWindow_ReplacesHiddenWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.Documents[0];
        var (window, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        var isWindowClosed = false;
        window.Closed += (_, _) => isWindowClosed = true;
        window.Close();

        // Act
        await desktop.CloseDocumentAsync(desktop.Addin.Revit.Session.ActiveDocument!, cancellationToken);
        await desktop.ShowWindowAsync(document.Id, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isWindowClosed).IsTrue();
            await Assert.That(projectWindow.ViewModel.Document.Id).IsEqualTo(document.Id);
            await Assert.That(desktop.Windows).Count().IsEqualTo(2);
        }
    }

    [Test]
    public async Task Close_TwoWindows_HidesOnlyLastOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        projectWindow.Open(Section.Modules);
        var closedWindows = new List<Window>();
        window.Closed += (_, _) => closedWindows.Add(window);
        projectWindow.Closed += (_, _) => closedWindows.Add(projectWindow);

        // Act
        window.Close();
        projectWindow.Close();
        var requestedWindow = await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(closedWindows).IsEquivalentTo(new Window[] { window });
            await Assert.That(requestedWindow).IsSameReferenceAs(projectWindow);
            await Assert.That(projectWindow.ViewModel.Section).IsEqualTo(Section.Modules);
        }
    }

    [Test]
    public async Task Close_OtherDocumentRequestsWindow_OpensNewWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Close();
        await desktop.ActivateDocumentAsync(await desktop.OpenDocumentAsync(cancellationToken), cancellationToken);

        // Act
        var projectWindow = await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        await Assert.That(projectWindow).IsNotSameReferenceAs(window);
        await Assert.That(window.IsVisible).IsFalse();
    }

    [Test]
    public async Task Close_ResizedWindow_SavesPlaceForNextWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(static settings => settings with { IsWindowSizeRemembered = true });
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Position = new PixelPoint(100, 50);
        window.Resize(width: 1000, height: 700);
        await desktop.ActivateDocumentAsync(await desktop.OpenDocumentAsync(cancellationToken), cancellationToken);

        // Act
        window.Close();
        var projectWindow = await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        await Assert.That(projectWindow.Position).IsEqualTo(new PixelPoint(100, 50));
        await Assert.That(projectWindow.ClientSize).IsEqualTo(new Size(1000, 700));
    }

    [Test]
    public async Task Follow_SelectionsOfTwoDocuments_ShowsEachInItsWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        var wall = desktop.Addin.Revit.Session.Documents[0].Walls[0];
        var level = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Levels")[0];

        // Act
        desktop.Select(wall);
        desktop.Select(level);
        await window.WaitAsync(() => window.SelectedElementIds.Any() && projectWindow.SelectedElementIds.Any(), cancellationToken);

        // Assert
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { wall.Id });
        await Assert.That(projectWindow.SelectedElementIds).IsEquivalentTo(new long?[] { level.Id });
    }

    [Test]
    public async Task Follow_DocumentWithoutWindow_ShowsSelectionWhenItsWindowOpens(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var project = await desktop.OpenDocumentAsync(cancellationToken);
        await desktop.ActivateDocumentAsync(project, cancellationToken);
        var level = project.GetElements("Levels")[0];
        var session = desktop.GetService<RevitSession>();

        // Act
        desktop.Select(level);
        await window.WaitAsync(() => session.GetSelection(project.Id).Count > 0, cancellationToken);
        var windowCount = desktop.Windows.Count;
        var windowObjectIds = window.Explorer.ObjectPath.ObjectIds;
        var projectWindow = await desktop.RequestWindowAsync(cancellationToken);
        await projectWindow.WaitAsync(() => projectWindow.SelectedElementIds.Any(), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(windowCount).IsEqualTo(1);
            await Assert.That(windowObjectIds).IsEmpty();
            await Assert.That(projectWindow.SelectedElementIds).IsEquivalentTo(new long?[] { level.Id });
        }
    }

    [Test]
    public async Task SelectInRevit_WindowOfInactiveDocument_PreservesBothWindows(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        var wall = desktop.Addin.Revit.Session.Documents[0].Walls[0];
        desktop.Select(wall);
        await window.WaitForObjectAsync(cancellationToken);
        await window.ShowMemberAsync("LevelId", cancellationToken);
        var step = window.Inspector.CurrentStep;
        var objectIds = projectWindow.Explorer.ObjectPath.ObjectIds;

        // Act
        window.Press(PhysicalKey.F6);
        await window.WaitAsync(() => wall.Document.Selection is [{ m_proxy.Element: var element }] && element != wall && window.Explorer.SelectionTracker.OpenSelectionTask is { IsCompleted: true }, cancellationToken);
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(window.Inspector.CurrentStep).IsSameReferenceAs(step);
        await Assert.That(projectWindow.Explorer.ObjectPath.ObjectIds).IsSameReferenceAs(objectIds);
    }

    [Test]
    public async Task SelectInRevit_ElementOfOtherDocument_ShowsItInWindowOfThatDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        var level = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Levels")[0];
        await desktop.Addin.OpenWindowAsync(level.Object);
        await projectWindow.WaitForObjectAsync(cancellationToken);
        await window.Explorer.Navigator.OpenAsync(projectWindow.Explorer.ObjectPath.ObjectIds);
        await projectWindow.Explorer.Navigator.OpenAsync(Array.Empty<string>());

        // Act
        await window.Explorer.SelectInRevitCommand.ExecuteAsync(null);
        await projectWindow.WaitAsync(() => projectWindow.SelectedElementIds.Any(), cancellationToken);

        // Assert
        await Assert.That(projectWindow.SelectedElementIds).IsEquivalentTo(new long?[] { level.Id });
    }

    [Test]
    public async Task Pick_StartedInWindow_OpensObjectOnlyInThisWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        await desktop.ActivateDocumentAsync(desktop.Addin.Revit.Session.Documents[0], cancellationToken);

        // Act
        projectWindow.Explorer.PickCommand.Execute(PickKind.Face);
        await projectWindow.WaitAsync(() => desktop.Addin.Selection.ActivePickKind is not null, cancellationToken);
        desktop.Addin.Selection.CompletePick(isCanceled: false);
        await projectWindow.WaitAsync(() => projectWindow.Explorer.ObjectPath.SelectedObjects.Count > 0, cancellationToken);

        // Assert
        await Assert.That(projectWindow.Explorer.ObjectPath.SelectedObjects.Single().Name).Contains("Face");
        await Assert.That(window.Explorer.ObjectPath.ObjectIds).IsEmpty().Because("the pick belongs to the window that started it");
    }

    [Test]
    public async Task SettingsChange_TwoDocumentWindows_AppliesToBoth(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        var windowsAboveRevit = desktop.RevitMainWindow.WindowsAbove.ToArray();

        // Act
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(static settings => settings with { IsAboveRevit = false, Background = WindowBackground.Solid });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(windowsAboveRevit).IsEquivalentTo(new Window[] { window, projectWindow });
            await Assert.That(desktop.RevitMainWindow.WindowsAbove).IsEmpty();
            await Assert.That(desktop.Windows).All(static openWindow => openWindow.ViewModel.Background is WindowBackground.Solid);
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Search_Path_BelongsToDocumentOfWindow(bool isPinned, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.Documents[0];
        var (window, _) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        if (isPinned)
        {
            window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
            window = desktop.Windows[2];
        }

        // Act
        await window.SearchAsync("Document.PathName", cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(window.Inspector.CurrentStep!.Target.Name).IsEqualTo(Path.GetFileNameWithoutExtension(document.Name)).Because("the other document is active");
    }

    [Test]
    public async Task Reference_CategoryOfWindow_CountsElementsOfItsDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.Documents[0];
        var (window, _) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        window.Reference.SelectedRow = window.GetIdentifier("BuiltInCategory.OST_Doors");
        await window.WaitForElementsAsync(cancellationToken);

        // Assert
        await Assert.That(window.Reference.Elements.Count).IsEqualTo(document.GetElements("Doors").Count).Because("the active document has no doors");
    }
}
