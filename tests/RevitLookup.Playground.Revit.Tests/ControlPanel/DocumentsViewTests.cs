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
using Avalonia.Threading;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Playground.Revit.ControlPanel;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Model.Units;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Revit.Tests.ControlPanel;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class DocumentsViewTests : IAsyncDisposable
{
    private const string SampleProjectName = "Snowdon Towers Sample Architectural.rvt";

    private readonly TestEmulator _emulator = new();

    private DesktopSession Session => _emulator.Session;

    private ControlPanelWindow Window => _emulator.GetService<ControlPanelWindow>();

    public ValueTask DisposeAsync()
    {
        return _emulator.DisposeAsync();
    }

    [Test]
    public async Task ProjectTile_Click_OpensOneMoreProjectAndActivatesIt()
    {
        // Arrange
        var revit = Session.Addin.Revit;
        Window.ShowTab("Documents");

        // Act
        Window.ClickButton("Empty project");
        var headerOfEmptyProject = GetHeaderTexts();
        Window.ClickButton("Medium project");
        var headerOfMediumProject = GetHeaderTexts();
        Window.ClickButton("Empty project");
        var cards = GetProjectCards();
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(headerOfEmptyProject).IsEqualTo(("Project1", "Active document, empty project", "Open, change, and save models as in Revit"));
            await Assert.That(headerOfMediumProject).IsEqualTo(("Riverside Office Tower.rvt", "Active document, 5,000 elements", "Open, change, and save models as in Revit"));
            await Assert.That(cards).IsEquivalentTo([(SampleProjectName, "5,000 elements", false), ("Project1", "Empty project", false), ("Riverside Office Tower.rvt", "5,000 elements", false), ("Project2", "Empty project", true)], CollectionOrdering.Matching);
            await Assert.That(Session.Addin.Revit).IsSameReferenceAs(revit);
        }
    }

    [Test]
    public async Task ProjectTile_DoubleClick_OpensTwoProjects()
    {
        // Arrange
        Window.ShowTab("Documents");
        var tile = Window.FindButton("Empty project");

        // Act
        Window.DoubleClick(tile);
        var cards = GetProjectCards();
        var tileAfterClicks = Window.FindButton("Empty project");
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(cards.Select(static card => card.Name)).IsEquivalentTo([SampleProjectName, "Project1", "Project2"], CollectionOrdering.Matching).Because("each click on a button repeats its action");
            await Assert.That(tileAfterClicks).IsSameReferenceAs(tile);
        }
    }

    [Test]
    public async Task ProjectCard_ClickAndEnterKey_ActivateProject()
    {
        // Arrange
        Window.ShowTab("Documents");
        Window.ClickButton("Empty project");

        // Act
        Window.Click(Window.Find<SettingsCard>(SampleProjectName));
        var cardsAfterClick = GetProjectCards();
        var clickableCards = Window.FindVisible<SettingsCard>().Where(static card => card is { DataContext: ProjectViewModel, IsClickEnabled: true }).Select(static card => $"{card.Header}").ToArray();
        Window.Find<SettingsCard>("Project1").Focus();
        Window.Press(PhysicalKey.Enter);
        var titleAfterEnterKey = Window.Header.Title;
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(cardsAfterClick).IsEquivalentTo([(SampleProjectName, "5,000 elements", true), ("Project1", "Empty project", false)], CollectionOrdering.Matching);
            await Assert.That(clickableCards).IsEquivalentTo(["Project1"]).Because("a click on the active project changes nothing");
            await Assert.That(titleAfterEnterKey).IsEqualTo("Project1");
        }
    }

    [Test]
    public async Task CloseButton_Click_ClosesProjectAndFocusesNextControl()
    {
        // Arrange
        Window.ShowTab("Documents");
        Window.ClickButton("Empty project");
        Window.ClickButton("Empty project");

        // Act
        Window.ClickButton("Close Project1");
        var cardsAfterFirstClose = GetProjectCards();
        var focusedCard = GetFocusedName();
        Window.ClickButton("Close Project2");
        var cardsAfterSecondClose = GetProjectCards();
        var focusedCardOfLastProject = GetFocusedName();
        Window.ClickButton($"Close {SampleProjectName}");
        var focusedTile = GetFocusedName();
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(cardsAfterFirstClose).IsEquivalentTo([(SampleProjectName, "5,000 elements", false), ("Project2", "Empty project", true)], CollectionOrdering.Matching);
            await Assert.That(focusedCard).IsEqualTo("Close Project2");
            await Assert.That(cardsAfterSecondClose).IsEquivalentTo([(SampleProjectName, "5,000 elements", true)]);
            await Assert.That(focusedCardOfLastProject).IsEqualTo($"Close {SampleProjectName}");
            await Assert.That(focusedTile).IsEqualTo("Empty project");
        }

        string? GetFocusedName() => ControlPanelExtensions.GetName((Control)Window.FocusManager!.GetFocusedElement()!);
    }

    [Test]
    public async Task CloseButton_LastProject_DisablesActionsUntilProjectOpens()
    {
        // Arrange
        string[] actionNames = ["Units", "Selection", "Delete", "Renumber", "Undo", "Save", "Export"];
        Window.ShowTab("Documents");

        // Act
        Window.ClickButton($"Close {SampleProjectName}");
        var header = GetHeaderTexts();
        var cards = GetProjectCards();
        var texts = Window.Texts;
        var enabledActionsOfClosedProject = GetEnabledActions();
        Window.ClickButton("Medium project");
        var enabledActions = GetEnabledActions();
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(header).IsEqualTo(("No open documents", null, "Open a project to inspect its elements"));
            await Assert.That(cards).IsEmpty();
            await Assert.That(texts).DoesNotContain("Open Documents");
            await Assert.That(enabledActionsOfClosedProject).IsEmpty();
            await Assert.That(enabledActions).IsEquivalentTo(["Units", "Selection", "Renumber", "Save", "Export"]);
            await Assert.That(Session.Addin.Revit.Session.ActiveDocument?.Name).IsEqualTo(SampleProjectName);
        }

        string[] GetEnabledActions() => [.. Window.FindVisible<Control>().Where(static control => control is ComboBox or Segmented or Button and not SettingsCard && control.IsEffectivelyEnabled).Select(static control => $"{ControlPanelExtensions.GetName(control)}").Where(actionNames.Contains)];
    }

    [Test]
    public async Task Units_Click_ChangesActiveProject()
    {
        // Arrange
        Window.ShowTab("Documents");

        // Act
        Window.ClickOption("Units", "Imperial");
        var firstProject = GetState();
        Window.ClickButton("Medium project");
        var secondProject = GetState();
        Window.Click(Window.Find<SettingsCard>(SampleProjectName));
        var activatedProject = GetState();
        Window.ClickButton("Undo");
        var projectAfterUndo = GetState();
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(firstProject).IsEqualTo(("Imperial", "Last change: Project Units"));
            await Assert.That(secondProject).IsEqualTo(("Metric", "No changes"));
            await Assert.That(activatedProject).IsEqualTo(firstProject);
            await Assert.That(projectAfterUndo).IsEqualTo(secondProject);
        }

        (string? Units, string? LastChange) GetState() => (Window.GetVisibleOption("Units"), GetDescription("Undo"));
    }

    [Test]
    public async Task Elements_SecondProject_HasOwnSelectionAndChanges()
    {
        // Arrange
        Window.ShowTab("Documents");
        Window.Choose("Selection", "Door");
        Window.ClickButton("Renumber");

        // Act
        Window.ClickButton("Medium project");
        var stateOfSecondProject = GetState();
        Window.Choose("Selection", "Wall");
        Window.ClickButton("Delete");
        var stateAfterDeletion = GetState();
        Window.Click(Window.Find<SettingsCard>(SampleProjectName));
        var stateOfFirstProject = GetState();
        Window.ClickButton("Undo");
        var stateAfterUndo = GetState();
        Window.Click(Window.Find<SettingsCard>("Riverside Office Tower.rvt"));
        var lastStateOfSecondProject = GetState();
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(stateOfSecondProject).IsEqualTo(("None", "No changes"));
            await Assert.That(stateAfterDeletion.Option).IsEqualTo("None");
            await Assert.That(stateAfterDeletion.LastChange).StartsWith("Last change: Delete ");
            await Assert.That(stateOfFirstProject).IsEqualTo(("Door", "Last change: Renumber doors"));
            await Assert.That(stateAfterUndo).IsEqualTo(("Door", "No changes"));
            await Assert.That(lastStateOfSecondProject).IsEqualTo(stateAfterDeletion);
        }

        (string? Option, string? LastChange) GetState() => (Window.GetOption("Selection"), GetDescription("Undo"));
    }

    [Test]
    public async Task Elements_SelectDeleteAndUndo_FollowRevit()
    {
        // Arrange
        Window.ShowTab("Documents");
        var document = Session.Addin.Revit.Session.ActiveDocument!;

        // Act
        Window.Choose("Selection", "Door");
        var selectionText = GetDescription("Delete selection");
        Window.ClickButton("Delete");
        var textsAfterDeletion = (GetDescription("Delete selection"), GetDescription("Undo"));
        var elementAfterDeletion = document.FindElement(350211);
        var canDelete = Window.FindButton("Delete").IsEffectivelyEnabled;
        var optionAfterDeletion = Window.GetOption("Selection");
        Window.ClickButton("Undo");
        var textAfterUndo = GetDescription("Undo");
        var canUndo = Window.FindButton("Undo").IsEffectivelyEnabled;
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(selectionText).IsEqualTo("Doors: Single Flush 900 x 2100, ID 350211");
            await Assert.That(textsAfterDeletion).IsEqualTo(("No selected elements", "Last change: Delete Single Flush 900 x 2100"));
            await Assert.That(elementAfterDeletion).IsNull();
            await Assert.That(canDelete).IsFalse();
            await Assert.That(optionAfterDeletion).IsEqualTo("None");
            await Assert.That(textAfterUndo).IsEqualTo("No changes");
            await Assert.That(canUndo).IsFalse();
            await Assert.That(document.FindElement(350211)).IsNotNull();
        }
    }

    [Test]
    [Arguments("Wall", "Walls")]
    [Arguments("Door", "Doors")]
    [Arguments("Room", "Rooms")]
    [Arguments("Level", "Levels")]
    public async Task Selection_OptionOfCategory_SelectsOneElementUntilOptionNone(string option, string expectedCategory)
    {
        // Arrange
        Window.ShowTab("Documents");

        // Act
        Window.Choose("Selection", option);
        var selectedElements = Session.Addin.Selection.SelectedElements;
        Window.Choose("Selection", "None");
        var elementsOfOptionNone = Session.Addin.Selection.SelectedElements;
        var selectionText = GetDescription("Delete selection");
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(selectedElements.Select(static element => element.Category.Name)).IsEquivalentTo([expectedCategory]);
            await Assert.That(elementsOfOptionNone).IsEmpty();
            await Assert.That(selectionText).IsEqualTo("No selected elements");
        }
    }

    [Test]
    [Arguments("Empty project", new[] { "None", "Level" })]
    [Arguments("Medium project", new[] { "None", "Wall", "Door", "Room", "Level", "Doors of a level" })]
    public async Task Selection_Project_OffersOnlyItsElements(string projectSize, string[] expectedOptions)
    {
        // Arrange
        Window.ShowTab("Documents");

        // Act
        Window.ClickButton(projectSize);
        var options = Window.Find<ComboBox>("Selection").Items.Cast<SelectionOption>().Select(static option => option.Name).ToArray();
        var selectedOption = Window.GetOption("Selection");
        Window.Close();

        // Assert
        await Assert.That(options).IsEquivalentTo(expectedOptions, CollectionOrdering.Matching);
        await Assert.That(selectedOption).IsEqualTo("None");
    }

    [Test]
    public async Task Selection_OtherElementsOfRevitLookup_AreNotReplaced()
    {
        // Arrange
        Window.ShowTab("Documents");
        var lastWall = Session.Addin.Revit.Session.ActiveDocument!.GetElements("Walls")[^1];

        // Act
        Session.Addin.Selection.Select([lastWall]);
        Dispatcher.UIThread.RunJobs();
        var option = Window.GetOption("Selection");
        Window.Close();

        // Assert
        await Assert.That(option).IsEqualTo("Other elements");
        await Assert.That(Session.Addin.Selection.SelectedElements).IsEquivalentTo([lastWall]);
    }

    [Test]
    public async Task Selection_DoorsOfLevel_SelectsAllDoorsOfOneLevel()
    {
        // Arrange
        Window.ShowTab("Documents");

        // Act
        Window.Choose("Selection", "Doors of a level");
        var selectedElements = Session.Addin.Selection.SelectedElements;
        var selectionText = GetDescription("Delete selection");
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(selectedElements.Count).IsGreaterThan(1);
            await Assert.That(selectedElements.Select(static element => (element.Category.Name, element.Level)).Distinct()).HasSingleItem();
            await Assert.That(selectionText).IsEqualTo($"Doors: {selectedElements.Count} elements");
        }
    }

    [Test]
    public async Task Undo_RenumberedDoors_ReturnsMarks()
    {
        // Arrange
        var document = Session.Addin.Revit.Session.ActiveDocument!;
        Window.ShowTab("Documents");

        // Act
        Window.ClickButton("Renumber");
        var markAfterChange = document.FindElement(350211)!.Mark;
        var lastChangeText = GetDescription("Undo");
        Window.ClickButton("Undo");
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(markAfterChange).IsEqualTo("101");
            await Assert.That(lastChangeText).IsEqualTo("Last change: Renumber doors");
            await Assert.That(document.FindElement(350211)!.Mark).IsEqualTo("1");
        }
    }

    [Test]
    public async Task Renumber_RejectedChange_ShowsMessageAndChangesNothing()
    {
        // Arrange
        Window.ShowTab("Revit");
        Window.Click(Window.Find<ToggleSwitch>("Reject changes"));
        Window.OpenTab("Documents");

        // Act
        Window.ClickButton("Renumber");
        var message = Window.FindVisible<InfoBar>().Select(static infoBar => $"{infoBar.Title}: {infoBar.Message}").ToArray();
        var markAfterRejection = Session.Addin.Revit.Session.ActiveDocument!.FindElement(350211)!.Mark;
        Window.OpenTab("Revit");
        Window.Click(Window.Find<ToggleSwitch>("Reject changes"));
        Window.OpenTab("Documents");
        Window.ClickButton("Renumber");
        var messagesAfterChange = Window.FindVisible<InfoBar>().ToArray();
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(message).IsEquivalentTo(["Revit rolled back the change: Can't keep elements joined."]);
            await Assert.That(markAfterRejection).IsEqualTo("1");
            await Assert.That(messagesAfterChange).IsEmpty();
            await Assert.That(Session.Addin.Revit.Session.ActiveDocument!.FindElement(350211)!.Mark).IsEqualTo("101");
        }
    }

    [Test]
    [Arguments("Save", null, "DocumentSaving", "DocumentSaved", "Succeeded")]
    [Arguments("Save", "Cancel saving", "DocumentSaving", "DocumentSaved", "Cancelled")]
    [Arguments("Export", null, "FileExporting", "FileExported", "Succeeded")]
    [Arguments("Export", "Fail to export", "FileExporting", "FileExported", "Failed")]
    public async Task EventsRow_Click_RaisesEventsWithStatus(string buttonName, string? errorName, string expectedFirstEvent, string expectedLastEvent, string expectedStatus, CancellationToken cancellationToken)
    {
        // Arrange
        var contracts = Session.Addin.CreateCommandContracts();
        var events = await RecordEventsAsync(contracts.Events!, cancellationToken);
        Window.ShowTab("Revit");

        if (errorName is not null)
        {
            Window.Click(Window.Find<ToggleSwitch>(errorName));
        }

        Window.OpenTab("Documents");

        // Act
        Window.ClickButton(buttonName);
        var status = await contracts.Inspection!.ReadMembersAsync(new ReadMembersRequest { ObjectIds = [events[^1].ObjectId], MemberPaths = ["Status"], MaxItemCount = 1, MaxTextLength = 200, TimeLimitMilliseconds = int.MaxValue }, cancellationToken);
        Window.Close();

        // Assert
        await Assert.That(events.Select(static recordedEvent => recordedEvent.Name.Split('.')[^1])).IsEquivalentTo([expectedFirstEvent, expectedLastEvent], CollectionOrdering.Matching);
        await Assert.That(status.Objects[0].Members[0].Value!.Text).IsEqualTo(expectedStatus);
    }

    [Test]
    [Arguments("1", 1)]
    [Arguments("10,000", 10_000)]
    public async Task RandomEvents_Click_RaisesSelectedNumber(string option, int expectedCount, CancellationToken cancellationToken)
    {
        // Arrange
        var events = await RecordEventsAsync(Session.Addin.CreateCommandContracts().Events!, cancellationToken);
        Window.ShowTab("Documents");

        // Act
        Window.Choose("Number of events", option);
        Window.ClickButton("Raise");
        Window.Close();

        // Assert
        await Assert.That(events).Count().IsEqualTo(expectedCount);
    }

    private (string? Title, string? State, string? Description) GetHeaderTexts()
    {
        return (Window.Header.Title, Window.Header.State, Window.Header.Description);
    }

    private (string Name, string Size, bool IsActive)[] GetProjectCards()
    {
        return [.. Window.FindVisible<SettingsCard>().Where(static card => card.DataContext is ProjectViewModel).Select(static card => ($"{card.Header}", $"{card.Description}", card.GetVisualDescendants().OfType<Badge>().Single().IsVisible))];
    }

    private string? GetDescription(string cardName)
    {
        return Window.FindVisible<SettingsCard>().Single(card => card.Header as string == cardName).Description as string;
    }

    private async Task<IReadOnlyList<RecordedEvent>> RecordEventsAsync(IEvents contract, CancellationToken cancellationToken)
    {
        var events = new List<RecordedEvent>();
        contract.Raised += (_, recordedEvent) => events.Add(recordedEvent);
        await contract.SubscribeAsync(new SubscribeRequest { Names = [.. Session.Addin.Events.ArgumentTypes.Keys] }, cancellationToken);

        return events;
    }
}
