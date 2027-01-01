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
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.BottomPanel;
using RevitLookup.Desktop.BottomPanel.Events.Arguments;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Tests.BottomPanel.Events;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Editing;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Steps;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class UnknownObjectTests
{
    [Test]
    public async Task TryAgain_ElementOfTree_OpensItByItsPath(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var previousId = window.Inspector.ObjectIds.Single();

        // Act
        await ForgetAsync(desktop, [previousId], cancellationToken);
        window.Inspector.RefreshCommand.Execute(null);
        var message = await ReadMessageAsync(window, cancellationToken);
        ClickTryAgain(window);
        await window.WaitForMembersAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(message).IsEqualTo(("Reading the object failed", "Select the object again"));
            await Assert.That(window.Inspector.ObjectIds.Single()).IsNotEqualTo(previousId);
            await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { desktop.Walls[0].Id });
            await Assert.That(window.FindVisible<EmptyState>()).IsEmpty();
            await Assert.That(window.Inspector.Runner.ErrorMessage).IsNull();
            await Assert.That(window.Explorer.Runner.ErrorMessage).IsNull();
        }
    }

    [Test]
    public async Task TryAgain_ItemOfCollection_OpensItByItsPath(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        await window.SearchAsync("Commands", cancellationToken);
        await window.WaitAsync(() => window.VisibleRows.OfType<ItemRow>().Any(static item => !item.IsUnread), cancellationToken);
        var item = window.VisibleRows.OfType<ItemRow>().First();

        // Act
        await ForgetAsync(desktop, [item.ObjectId], cancellationToken);
        item.OpenCommand.Execute(null);
        var message = await ReadMessageAsync(window, cancellationToken);
        var names = window.Inspector.Path.Select(static step => step.Target.Name).ToArray();
        ClickTryAgain(window);
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep: MembersStep { InspectedObject: not null, Failure: null } }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(message).IsEqualTo(("Reading the object failed", "Select the object again"));
            await Assert.That(((MembersStep)window.Inspector.CurrentStep!).InspectedObject!.Path).IsEqualTo(item.Item!.Path);
            await Assert.That(window.Inspector.Path.Select(static step => step.Target.Name)).IsEquivalentTo(names, CollectionOrdering.Matching);
            await Assert.That(names).Count().IsEqualTo(2);
        }
    }

    [Test]
    public async Task TryAgain_DeletedElement_ShowsSameMessage(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        await ForgetAsync(desktop, window.Inspector.ObjectIds, cancellationToken);
        window.Inspector.RefreshCommand.Execute(null);
        var message = await ReadMessageAsync(window, cancellationToken);
        var openedCount = desktop.Requests!.Count("inspection/open");

        // Act
        ModelCommands.Delete(desktop.Addin.Revit, [desktop.Walls[0]]);
        ClickTryAgain(window);
        await window.WaitAsync(() => desktop.Requests.Count("inspection/open") > openedCount && !window.IsReplacing, cancellationToken);
        var nextMessage = await ReadMessageAsync(window, cancellationToken);

        // Assert
        await Assert.That(nextMessage).IsEqualTo(message);
    }

    [Test]
    public async Task Read_ItemOfCollection_ShowsNoDeletion(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        await window.SearchAsync("Commands", cancellationToken);
        await window.WaitAsync(() => window.VisibleRows.OfType<ItemRow>().Any(static item => !item.IsUnread), cancellationToken);
        var lastItem = (ItemRow)window.Inspector.CurrentStep!.Rows[^1];

        // Act
        await ForgetAsync(desktop, [lastItem.ObjectId], cancellationToken);
        window.RowList.ScrollIntoView(lastItem);
        await window.WaitAsync(() => !lastItem.IsUnread, cancellationToken);

        // Assert
        await Assert.That(lastItem.Failure!.Title).IsEqualTo("Reading the object failed");
        await Assert.That(lastItem.Failure.Reason).IsEqualTo("Select the object again");
    }

    [Test]
    public async Task RunAction_CommandThatObjectLost_NamesCommand(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var targetedAction = new TargetedAction(window.Inspector.ObjectIds.Single(), new ObjectAction { Id = "unknown", Name = "Open View", CanExecute = true, ChangesModel = false });

        // Act
        await window.Inspector.RunActionCommand.ExecuteAsync(targetedAction);
        await window.Explorer.RunActionCommand.ExecuteAsync(targetedAction);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Inspector.Runner.ErrorMessage).IsEqualTo("\"Open View\" is not available. Select the object again.");
            await Assert.That(window.Explorer.Runner.ErrorMessage).IsEqualTo(window.Inspector.Runner.ErrorMessage);
        }
    }

    [Test]
    public async Task RunAction_ObjectOfDetails_ShowsNoIdentifier(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Resize(width: 1400, height: 860);
        await window.WaitForMembersAsync(cancellationToken);
        await window.SearchAsync("Commands", cancellationToken);
        await window.WaitAsync(() => window.VisibleRows.OfType<ItemRow>().Any(static item => !item.IsUnread), cancellationToken);
        var item = window.VisibleRows.OfType<ItemRow>().First();
        window.Select(item.Name);
        var details = window.Inspector.Details;
        await window.WaitAsync(() => details.Content?.ObjectId == item.ObjectId && details.Content.Actions.Count > 0, cancellationToken);

        // Act
        await ForgetAsync(desktop, [item.ObjectId], cancellationToken);
        await details.RunActionCommand.ExecuteAsync(details.Content!.Actions[0]);

        // Assert
        await Assert.That(details.Runner.ErrorMessage).IsEqualTo("\"Run in Revit\" is not available. Select the object again.");
    }

    [Test]
    public async Task Delete_ElementOfTree_ShowsNoTextAboutViews(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        await ForgetAsync(desktop, [..(await window.Explorer.DescribeSelectionAsync()).Select(static rowObject => rowObject.ObjectId)], cancellationToken);
        window.Explorer.DeleteCommand.Execute(null);
        await window.WaitAsync(() => window.FindVisible<ContentDialog>().Any(), cancellationToken);
        window.Click(window.FindVisible<ContentDialog>().Single().FindVisible<Button>().Single(static button => button.Content is "Delete"));
        await window.WaitAsync(() => window.Explorer.Runner.ErrorMessage is not null, cancellationToken);

        // Assert
        await Assert.That(window.Explorer.Runner.ErrorMessage).IsEqualTo("Select the object again.");
    }

    [Test]
    public async Task TryAgain_ArgumentsOfEvent_ShowsSameMessage(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        await window.WaitForEventsAsync(count: 2, cancellationToken);
        window.ClickTableRow(events.Rows[0], count: 2);
        await window.WaitAsync(() => window.Members.Count > 0 && window.Members.All(static member => !member.IsUnread), cancellationToken);
        await ForgetAsync(desktop, window.Inspector.ObjectIds, cancellationToken);
        window.Inspector.RefreshCommand.Execute(null);
        var message = await ReadMessageAsync(window, cancellationToken);
        var openedCount = desktop.Requests!.Count("inspection/open");

        // Act
        ClickTryAgain(window);
        await window.WaitAsync(() => desktop.Requests.Count("inspection/open") > openedCount && !window.IsReplacing, cancellationToken);
        var nextMessage = await ReadMessageAsync(window, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(message).IsEqualTo(("Reading the object failed", "Select the object again"));
            await Assert.That(nextMessage).IsEqualTo(message);
        }
    }

    [Test]
    public async Task TryAgain_PreviousStepOfPath_OpensItByItsPath(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.GetMember("GetValidWrappingLocationIndices()").OpenCommand.Execute(null);
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep: ItemsStep { Rows.Count: 3 } }, cancellationToken);
        var previousStep = window.Inspector.Path[0];

        // Act
        await ForgetAsync(desktop, previousStep.Target.ObjectIds, cancellationToken);
        window.Inspector.GoBackCommand.Execute(null);
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.Path.Count: 1 }, cancellationToken);
        window.Inspector.RefreshCommand.Execute(null);
        await ReadMessageAsync(window, cancellationToken);
        ClickTryAgain(window);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(window.Inspector.ObjectIds).IsNotEquivalentTo(previousStep.Target.ObjectIds);
        await Assert.That(window.Inspector.CurrentStep!.Failure).IsNull();
    }

    [Test]
    public async Task Read_ArgumentsOfEvent_ShowsNoIdentifier(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        window.BottomPanel.OpenTab = null;
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        await window.WaitAsync(() => events.Rows.Count == 2, cancellationToken);

        // Act
        await ForgetAsync(desktop, [..events.Rows.Select(static row => row.Event.ObjectId)], cancellationToken);
        window.BottomPanel.OpenTab = BottomPanelTab.Events;
        await window.WaitForEventsAsync(count: 2, cancellationToken);

        // Assert
        await Assert.That(events.Rows).All(static row => row.Failure == "Revit released the arguments");
    }

    [Test]
    public async Task Read_ItemsOfArguments_ShowsReasonAboveValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1400, height: 860);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        ModelCommands.RenumberDoors(desktop.Addin.Revit);
        await window.WaitForEventsAsync(count: 2, cancellationToken);
        var row = events.Rows.Single(static row => row.Name is "DocumentChanged");
        events.SelectedRow = events.Rows.Single(other => other != row);

        // Act
        await ForgetAsync(desktop, [row.Event.ObjectId], cancellationToken);
        events.SelectedRow = row;
        var arguments = window.FindVisible<EventArgumentsView>().Single();
        await window.WaitAsync(() => arguments.FindVisible<InfoBar>().Any(), cancellationToken);

        // Assert
        var message = arguments.FindVisible<InfoBar>().Single();
        await Assert.That((message.Title, message.Message)).IsEqualTo(("Reading the items failed", "Revit released the arguments"));
        await Assert.That(events.Arguments.Content!.Members).IsNotEmpty().And.All(static member => member.Items.All(static item => !item.IsPending));
        events.SelectedRow = events.Rows.Single(other => other != row);
        await window.WaitAsync(() => !arguments.FindVisible<InfoBar>().Any(), cancellationToken);
    }

    [Test]
    public async Task Read_MembersOfArguments_ShowsReasonInPlaceOfNoArguments(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1400, height: 860);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        desktop.Select(desktop.Walls[0]);
        await window.WaitAsync(() => events.Rows.Count == 1, cancellationToken);
        var receivedIds = new List<string>();
        desktop.GetService<IEvents>().Raised += (_, revitEvent) => receivedIds.Add(revitEvent.ObjectId);

        // Act
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        await window.WaitAsync(() => receivedIds.Count == 2, cancellationToken);
        await ForgetAsync(desktop, receivedIds, cancellationToken);
        timeProvider.Advance(TimeSpan.FromMilliseconds(100));
        await window.WaitAsync(() => events.Rows.Count == 3, cancellationToken);

        // Assert
        var texts = window.FindVisible<EventArgumentsView>().Single().FindVisible<TextBlock>().Select(static text => text.Text);
        await Assert.That(events.Rows.Take(2).Select(static row => row.Text)).All(static text => text == "Revit released the arguments");
        await Assert.That(texts).Contains("Revit released the arguments").And.DoesNotContain("No arguments");
    }

    private static Task ForgetAsync(ConnectedDesktop desktop, IReadOnlyList<string> objectIds, CancellationToken cancellationToken)
    {
        return desktop.GetService<IInspection>().ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = objectIds }, cancellationToken);
    }

    private static async Task<(string? Header, string? Description)> ReadMessageAsync(LookupWindow window, CancellationToken cancellationToken)
    {
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep.Failure: not null }, cancellationToken);
        ConnectedDesktop.Settle();
        var emptyState = window.FindVisible<EmptyState>().Single();

        return (emptyState.Header, emptyState.Description);
    }

    private static void ClickTryAgain(LookupWindow window)
    {
        window.Click(window.FindVisible<EmptyState>().Single().FindVisible<Button>().Single());
    }
}
