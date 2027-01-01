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
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Rows;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Editing;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;
using RevitLookup.Testing.Timing;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Steps;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class InspectorFailureTests
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TryAgain_ElementThatRevitCannotRead_ShowsExceptionUntilReading(bool isDirect, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, isDirect: isDirect);
        desktop.Addin.Revit.Settings = new EmulatorSettings { ShouldFailReading = true };

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await WaitForFailureAsync(window, cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var emptyState = window.FindVisible<EmptyState>().Single();
        var (header, description) = (emptyState.Header, emptyState.Description);
        var hasList = window.FindVisible<RowListView>().Any();
        desktop.Addin.Revit.Settings = new EmulatorSettings();
        ClickTryAgain(window);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(header).IsEqualTo("Reading the object failed");
            await Assert.That(description).IsEqualTo("InternalException: A managed exception was thrown by Revit or by one of its external applications.");
            await Assert.That(hasList).IsFalse();
            await Assert.That(window.Explorer.ErrorMessage).IsNull().Because("the list shows the exception");
            await Assert.That(window.FindVisible<EmptyState>()).IsEmpty();
            await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { desktop.Walls[0].Id }).Because("the commands of the tree require the description of the element");
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TryAgain_DeletedElement_ShowsMembersAfterUndo(bool isDirect, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider(), isDirect: isDirect);
        var wall = desktop.Walls[0];
        var window = await OpenDeletedElementAsync(desktop, wall, cancellationToken);

        // Act
        desktop.Addin.Revit.Undo();
        ClickTryAgain(window);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(window.Inspector.CurrentStep!.Failure).IsNull();
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { wall.Id });
        await Assert.That(window.GetMember("CrossSection").Text).IsEqualTo("Vertical");
    }

    [Test]
    public async Task RefreshTree_UndoneDeletion_ShowsMembersInList(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var window = await OpenDeletedElementAsync(desktop, desktop.Walls[0], cancellationToken);

        // Act
        desktop.Addin.Revit.Undo();
        window.Explorer.RefreshCommand.Execute(null);
        await window.WaitForMembersAsync(cancellationToken);
        await window.WaitAsync(() => window.Inspector.CurrentStep!.Failure is null && !window.Explorer.LoadCommand.IsRunning, cancellationToken);
        await window.Explorer.DescribeSelectionAsync();
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.Explorer.Tree.SelectedRows.Select(static row => row.Object?.Element?.ElementId)).IsEquivalentTo(new long?[] { desktop.Walls[0].Id }).Because("the tree marks the element of the list");
        await Assert.That(window.FindVisible<RowListView>()).HasSingleItem();
        await Assert.That(window.FindVisible<EmptyState>()).IsEmpty();
    }

    [Test]
    public async Task TryAgain_SameFailure_ShowsNoListBetweenMessages(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await OpenDeletedElementAsync(desktop, desktop.Walls[0], cancellationToken);
        var step = window.Inspector.CurrentStep!;
        var failures = new List<InspectorFailure?>();
        step.PropertyChanged += (_, eventArgs) =>
        {
            if (eventArgs.PropertyName is nameof(InspectorStep.Failure))
            {
                failures.Add(step.Failure);
            }
        };

        // Act
        ClickTryAgain(window);
        await window.WaitAsync(() => !step.IsLoading, cancellationToken);

        // Assert
        await Assert.That(failures).IsEmpty();
        await Assert.That(step.Failure!.Title).IsEqualTo("The object is deleted");
    }

    [Test]
    public async Task TryAgain_SlowRevit_ShowsListAfterDelay(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await OpenDeletedElementAsync(desktop, desktop.Walls[0], cancellationToken);
        desktop.Addin.Revit.Undo();
        await desktop.ChangeDelayAsync(InspectorViewModel.ReplacementDelay * 2, cancellationToken);

        // Act
        ClickTryAgain(window);
        timeProvider.Advance(InspectorViewModel.ReplacementDelay - TimeSpan.FromMilliseconds(1));
        ConnectedDesktop.Settle();
        var hasMessageBeforeDelay = window.FindVisible<EmptyState>().Any();
        timeProvider.Advance(TimeSpan.FromMilliseconds(1));
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(hasMessageBeforeDelay).IsTrue();
        await Assert.That(window.FindVisible<EmptyState>()).IsEmpty();
        await Assert.That(window.FindVisible<RowListView>()).HasSingleItem();
    }

    [Test]
    public async Task Press_EscapeDuringReadingOfCollection_ShowsMessageUntilTryAgain(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = true;
        window.GetMember("GetValidWrappingLocationIndices()").OpenCommand.Execute(null);
        await desktop.ReportWaitAsync(cancellationToken);
        await window.WaitAsync(() => window.Inspector.IsWaiting, cancellationToken);
        timeProvider.Advance(InspectorViewModel.ReplacementDelay);
        ConnectedDesktop.Settle();
        var countText = window.Inspector.CurrentStep!.CountText;

        // Act
        window.Press(PhysicalKey.Escape);
        await window.WaitAsync(() => !window.Inspector.IsWaiting, cancellationToken);
        ConnectedDesktop.Settle();
        var header = window.FindVisible<EmptyState>().Single().Header;
        var hasSkeleton = window.FindVisible<Skeleton>().Any();
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitAsync(() => !window.FindVisible<InfoBar>().Any(), cancellationToken);
        ClickTryAgain(window);
        await window.WaitAsync(() => window.Inspector.CurrentStep is ItemsStep { Rows.Count: > 0 }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(countText).IsEmpty().Because("the number of the items is unknown");
            await Assert.That(header).IsEqualTo("The reading was canceled");
            await Assert.That(hasSkeleton).IsFalse();
            await Assert.That(window.Inspector.CurrentStep!.CountText).IsEqualTo("3 items");
            await Assert.That(window.FindVisible<EmptyState>()).IsEmpty();
        }
    }

    [Test]
    public async Task Refresh_ClosedConnection_ShowsNoFailure(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var step = window.Inspector.CurrentStep!;
        desktop.CloseRevit();
        await Polling.WaitUntilAsync(() => desktop.GetService<IHostApplicationLifetime>().ApplicationStopping.IsCancellationRequested, cancellationToken);

        // Act
        step.Refresh();
        await Polling.WaitUntilAsync(() => !step.IsLoading, cancellationToken);

        // Assert
        await Assert.That(step.Failure).IsNull();
        await Assert.That(step.Rows).IsNotEmpty();
    }

    [Test]
    public async Task Open_EmptyCollection_ShowsMessageWithoutButton(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var collection = await desktop.GetService<ObjectReader>().OpenAsync($"{desktop.Walls[0].Id}.GetStackedWallMemberIds()", documentId: null, cancellationToken);

        // Act
        window.Inspector.OpenPath([new CollectionTarget { ObjectId = collection.ObjectId, Name = collection.Name }]);
        await window.WaitAsync(() => window.Inspector.CurrentStep is ItemsStep { IsEmpty: true }, cancellationToken);
        ConnectedDesktop.Settle();
        var emptyState = window.FindVisible<EmptyState>().Single();
        var (header, buttonCount) = (emptyState.Header, emptyState.FindVisible<Button>().Count());
        window.Inspector.CurrentStep!.SearchText = "Wall";
        ConnectedDesktop.Settle();
        var emptySearch = window.FindVisible<EmptyState>().Single();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(header).IsEqualTo("No items");
            await Assert.That(buttonCount).IsEqualTo(0);
            await Assert.That(emptySearch.Header).IsEqualTo("No objects found");
            await Assert.That(emptySearch.FindVisible<Button>().Select(static button => button.Content)).IsEquivalentTo(new object?[] { "Show All" });
        }
    }

    /// <summary>
    ///     Opens an element and waits until the window shows its deletion.
    /// </summary>
    /// <remarks>With an unchanged clock, the window doesn't read the next change of the model itself.</remarks>
    private static async Task<LookupWindow> OpenDeletedElementAsync(ConnectedDesktop desktop, SampleElement element, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, element);
        await window.WaitForMembersAsync(cancellationToken);
        ModelCommands.Delete(desktop.Addin.Revit, [element]);
        await WaitForFailureAsync(window, cancellationToken);
        await window.WaitAsync(() => window.Explorer.Tree.SelectedRows.Count == 0 && !window.Explorer.LoadCommand.IsRunning, cancellationToken);

        return window;
    }

    private static async Task WaitForFailureAsync(LookupWindow window, CancellationToken cancellationToken)
    {
        await window.WaitAsync(() => window.Inspector.CurrentStep is { Failure: not null }, cancellationToken);
        ConnectedDesktop.Settle();
    }

    private static void ClickTryAgain(LookupWindow window)
    {
        window.Click(window.FindVisible<EmptyState>().Single().FindVisible<Button>().Single());
    }
}
