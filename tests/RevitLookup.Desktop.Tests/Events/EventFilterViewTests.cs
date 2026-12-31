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
using Avalonia.Headless;
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Contracts.Events;
using RevitLookup.Desktop.Events;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using RevitLookup.Desktop.Windows.BottomPanel;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Events;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class EventFilterViewTests
{
    private const string DocumentSaved = "Autodesk.Revit.ApplicationServices.Application.DocumentSaved";

    [Test]
    public async Task Open_NewInstallation_ExcludesOnlyRepeatingEvents(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 800);

        // Act
        var filter = await OpenFilterAsync(window, desktop, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(filter.Groups.Select(group => group.Name)).IsEquivalentTo(["UIApplication", "Application"], CollectionOrdering.Matching);
            await Assert.That(filter.Groups.SelectMany(group => group.Options).Where(option => !option.IsSelected).Select(option => option.Event.Name)).IsEquivalentTo(["Idling", "ProgressChanged"]);
            await Assert.That(filter.ResetCommand.CanExecute(null)).IsFalse();
            await Assert.That(window.FindVisible<EventFilterView>().Single().FindVisible<TextBox>().Single().IsKeyboardFocusWithin).IsTrue();
        }
    }

    [Test]
    public async Task Exclude_RecordedEvent_HidesItsRowsAndEndsSubscription(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 800);
        var filter = await OpenFilterAsync(window, desktop, cancellationToken);
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        await window.WaitForEventsAsync(count: 2, cancellationToken);

        // Act
        window.KeyTextInput("DocumentSaved");
        ConnectedDesktop.Settle();
        window.Click(window.FindVisible<EventFilterView>().Single().FindVisible<CheckBox>().First());
        await window.WaitAsync(() => !desktop.Addin.Events.SubscribedNames.Contains(DocumentSaved), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.BottomPanel.Events.Rows.Select(row => row.Name)).IsEquivalentTo(["DocumentSaving"]);
            await Assert.That(filter.ResetCommand.CanExecute(null)).IsTrue();
        }
    }

    [Test]
    public async Task Reset_ChangedSelection_RestoresDefault(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 800);
        var filter = await OpenFilterAsync(window, desktop, cancellationToken);
        var defaultNames = desktop.Addin.Events.SubscribedNames;
        filter.SelectNoneCommand.Execute(null);
        await window.WaitAsync(() => desktop.Addin.Events.SubscribedNames.Count == 1, cancellationToken);

        // Act
        window.Click(window.FindVisible<EventFilterView>().Single().FindVisible<Button>().Single(button => button.Content is "Default"));
        await window.WaitAsync(() => desktop.Addin.Events.SubscribedNames.Count > 1, cancellationToken);

        // Assert
        await Assert.That(desktop.Addin.Events.SubscribedNames).IsEquivalentTo(defaultNames);
        await Assert.That(filter.IsChanged).IsFalse();
    }

    [Test]
    public async Task Open_ErrorOfAddin_ShowsReasonUntilNextAttempt(CancellationToken cancellationToken)
    {
        // Arrange
        FailingEvents? events = null;
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => desktop.Contracts = desktop.Contracts with { Events = events = new FailingEvents(desktop.Contracts.Events!) });
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 800);
        window.BottomPanel.OpenTab = BottomPanelTab.Events;
        ConnectedDesktop.Settle();
        window.Click(window.FindVisible<EventsView>().Single().FindVisible<Button>().Single(button => button.Flyout is not null));

        // Act
        await window.WaitAsync(() => window.FindVisible<EventFilterView>().Single().FindVisible<EmptyState>().Any(), cancellationToken);
        var message = window.FindVisible<EventFilterView>().Single().FindVisible<EmptyState>().Single();
        var texts = (message.Header, message.Description);
        var canSelectAll = FindAllButton(window).IsEffectivelyEnabled;
        events!.IsFailing = false;
        window.Click(message.FindVisible<Button>().Single());
        await window.WaitAsync(() => window.FindVisible<EventFilterView>().Single().FindVisible<CheckBox>().Any(), cancellationToken);

        // Assert
        await Assert.That(texts).IsEqualTo(("Reading the events failed", FailingEvents.Message));
        await Assert.That(canSelectAll).IsFalse();
        await Assert.That(FindAllButton(window).IsEffectivelyEnabled).IsTrue();
        await Assert.That(window.FindVisible<EventFilterView>().Single().FindVisible<EmptyState>()).IsEmpty();
    }

    [Test]
    public async Task Exclude_EventBeforeRestart_RemainsExcluded(CancellationToken cancellationToken)
    {
        // Arrange
        string settings;
        using (var desktop = await ConnectedDesktop.StartAsync(cancellationToken))
        {
            var window = await desktop.RequestWindowAsync(cancellationToken);
            var filter = await OpenFilterAsync(window, desktop, cancellationToken);
            filter.Groups.SelectMany(group => group.Options).Single(option => option.Event.FullName == DocumentSaved).IsSelected = false;
            settings = await File.ReadAllTextAsync(GetSettingsPath(desktop), cancellationToken);
        }

        // Act
        using var restartedDesktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(GetSettingsPath(desktop))!);
            File.WriteAllText(GetSettingsPath(desktop), settings);
        });
        var restartedWindow = await restartedDesktop.RequestWindowAsync(cancellationToken);
        var restoredFilter = await OpenFilterAsync(restartedWindow, restartedDesktop, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(restoredFilter.Groups.SelectMany(group => group.Options).Where(option => !option.IsSelected).Select(option => option.Event.Name)).IsEquivalentTo(["Idling", "ProgressChanged", "DocumentSaved"]);
            await Assert.That(restartedDesktop.Addin.Events.SubscribedNames).DoesNotContain(DocumentSaved);
        }
    }

    private static async Task<EventFilterViewModel> OpenFilterAsync(MainWindow window, ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        window.Click(window.FindVisible<EventsView>().Single().FindVisible<Button>().Single(button => button.Flyout is not null));
        await window.WaitAsync(() => events.Filter.Groups.Count > 0, cancellationToken);

        return events.Filter;
    }

    private static Button FindAllButton(MainWindow window)
    {
        return window.FindVisible<EventFilterView>().Single().FindVisible<Button>().Single(static button => button.Content is "All");
    }

    private static string GetSettingsPath(ConnectedDesktop desktop)
    {
        return Path.Combine(desktop.Folders.RoamingPath, "2027", "Settings", "Events.json");
    }

    /// <summary>
    ///     Represents the events of an add-in that can't read their names until <see cref="IsFailing" /> changes.
    /// </summary>
    /// <param name="events">The events of the emulated add-in.</param>
    private sealed class FailingEvents(IEvents events) : IEvents
    {
        /// <summary>
        ///     The message of each failed request.
        /// </summary>
        public const string Message = "The add-in could not read the names";

        /// <inheritdoc />
        public event EventHandler<RecordedEvent>? Raised
        {
            add => events.Raised += value;
            remove => events.Raised -= value;
        }

        /// <summary>
        ///     Gets or sets a value indicating whether each request of the names fails.
        /// </summary>
        public bool IsFailing { get; set; } = true;

        /// <inheritdoc />
        public Task<GetEventNamesResult> GetNamesAsync(CancellationToken cancellationToken)
        {
            return IsFailing ? Task.FromException<GetEventNamesResult>(new InvalidOperationException(Message)) : events.GetNamesAsync(cancellationToken);
        }

        /// <inheritdoc />
        public Task SubscribeAsync(SubscribeRequest request, CancellationToken cancellationToken)
        {
            return events.SubscribeAsync(request, cancellationToken);
        }
    }
}
