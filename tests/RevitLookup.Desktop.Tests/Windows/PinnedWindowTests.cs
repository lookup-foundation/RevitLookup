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
using Avalonia.Input;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using RevitLookup.Desktop.Windows.Placement;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Windows;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class PinnedWindowTests
{
    [Test]
    public async Task Open_CommandAndSelection_PreserveObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Addin.Revit.Session.Documents[0].Walls;
        var window = await desktop.RequestWindowAsync(cancellationToken, walls[0]);
        await window.WaitForObjectAsync(cancellationToken);
        var pinnedWindow = OpenPinnedWindow(desktop, window);
        await pinnedWindow.WaitForObjectAsync(cancellationToken);

        // Act
        var requestedWindow = await desktop.RequestWindowAsync(cancellationToken, walls[1]);
        await window.WaitForObjectAsync(cancellationToken);
        desktop.Select(walls[2]);
        await window.WaitAsync(() => window.SelectedElementIds.SequenceEqual([walls[2].Id]), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(requestedWindow).IsSameReferenceAs(window);
            await Assert.That(desktop.Windows).Count().IsEqualTo(2);
            await Assert.That(pinnedWindow.Explorer.SelectionTracker.IsFollowing).IsFalse();
            await Assert.That(pinnedWindow.SelectedElementIds).IsEquivalentTo(new long?[] { walls[0].Id });
        }
    }

    [Test]
    public async Task Open_OtherSection_IgnoresSelection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Modules);

        // Act
        var pinnedWindow = OpenPinnedWindow(desktop, window);

        // Assert
        await Assert.That(pinnedWindow.ViewModel.IsFollowing).IsFalse();
        await Assert.That(window.ViewModel.IsFollowing).IsTrue();
    }

    [Test]
    public async Task Close_PinnedWindow_ClosesItAndPreservesSavedPlace(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(static settings => settings with { IsWindowSizeRemembered = true });
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var pinnedWindow = OpenPinnedWindow(desktop, window);
        var placement = desktop.GetService<SettingsFile<WindowPlacement>>().Current;
        pinnedWindow.Position = new PixelPoint(100, 50);
        pinnedWindow.Resize(width: 1000, height: 700);
        var isWindowClosed = false;
        pinnedWindow.Closed += (_, _) => isWindowClosed = true;

        // Act
        pinnedWindow.Close();

        // Assert
        await Assert.That(isWindowClosed).IsTrue();
        await Assert.That(desktop.GetService<SettingsFile<WindowPlacement>>().Current).IsEqualTo(placement);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task UpdateDocuments_DocumentCloses_ReceivesActiveDocumentWhileFollowing(bool isFollowing, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.Documents[0];
        var (window, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        var pinnedWindow = OpenPinnedWindow(desktop, window);
        pinnedWindow.Explorer.SelectionTracker.IsFollowing = isFollowing;

        // Act
        await desktop.CloseDocumentAsync(document, cancellationToken);

        // Assert
        await Assert.That(pinnedWindow.IsVisible).IsTrue();
        await Assert.That(pinnedWindow.ViewModel.Document.Id).IsEqualTo(isFollowing ? projectWindow.ViewModel.Document.Id : null);
    }

    [Test]
    public async Task IsFollowing_WindowWithoutDocument_ShowsSelectionOfActiveDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        var project = desktop.Addin.Revit.Session.ActiveDocument!;
        var level = project.GetElements("Levels")[0];
        var pinnedWindow = OpenPinnedWindow(desktop, window);
        desktop.Select(level);
        await projectWindow.WaitForObjectAsync(cancellationToken);
        await desktop.CloseDocumentAsync(desktop.Addin.Revit.Session.Documents[0], cancellationToken);

        // Act
        pinnedWindow.Explorer.SelectionTracker.IsFollowing = true;
        await pinnedWindow.WaitAsync(() => pinnedWindow.SelectedElementIds.Any(), cancellationToken);

        // Assert
        await Assert.That(pinnedWindow.ViewModel.Document.Id).IsEqualTo(project.Id);
        await Assert.That(pinnedWindow.SelectedElementIds).IsEquivalentTo(new long?[] { level.Id });
    }

    [Test]
    public async Task IsFollowing_WindowOfInactiveDocument_FollowsOnlyItsDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Addin.Revit.Session.Documents[0].Walls;
        var (window, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        var pinnedWindow = OpenPinnedWindow(desktop, window);
        pinnedWindow.Explorer.SelectionTracker.IsFollowing = true;

        // Act
        desktop.Select(desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Levels")[0]);
        await projectWindow.WaitForObjectAsync(cancellationToken);
        var objectIds = pinnedWindow.Explorer.ObjectPath.ObjectIds;
        desktop.Select(walls[0]);
        await pinnedWindow.WaitAsync(() => pinnedWindow.SelectedElementIds.Any(), cancellationToken);

        // Assert
        await Assert.That(objectIds).IsEmpty();
        await Assert.That(pinnedWindow.SelectedElementIds).IsEquivalentTo(new long?[] { walls[0].Id });
    }

    [Test]
    public async Task Title_OpenObjectChanges_StartsWithItsName(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Addin.Revit.Session.Documents[0].Walls;
        var documentTitle = $"{desktop.Addin.Revit.Session.Documents[0].Name} - RevitLookup";
        var window = await desktop.RequestWindowAsync(cancellationToken, walls[0]);
        await window.WaitForObjectAsync(cancellationToken);
        var pinnedWindow = OpenPinnedWindow(desktop, window);
        await pinnedWindow.WaitForObjectAsync(cancellationToken);
        var wallTitle = pinnedWindow.Title;

        // Act
        pinnedWindow.GetMember("LevelId").OpenCommand.Execute(null);
        ConnectedDesktop.RunJobs();
        await pinnedWindow.WaitForMembersAsync(cancellationToken);
        var valueTitle = pinnedWindow.Title;
        await desktop.RequestWindowAsync(cancellationToken, walls[1], walls[2]);
        await window.WaitForSelectionAsync(selectedRowCount: 2, cancellationToken);
        var otherPinnedWindow = OpenPinnedWindow(desktop, window);
        await otherPinnedWindow.WaitForSelectionAsync(selectedRowCount: 2, cancellationToken);
        ConnectedDesktop.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(wallTitle).IsEqualTo($"Wall {walls[0].Id} - {documentTitle}");
            await Assert.That(valueTitle).IsEqualTo($"LevelId - {documentTitle}").Because("the last step of the path has the name of the member");
            await Assert.That(otherPinnedWindow.Title).IsEqualTo($"2 objects - {documentTitle}");
            await Assert.That(window.Title).IsEqualTo(documentTitle);
        }
    }

    private static LookupWindow OpenPinnedWindow(ConnectedDesktop desktop, LookupWindow window)
    {
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);

        return desktop.Windows[^1];
    }
}
