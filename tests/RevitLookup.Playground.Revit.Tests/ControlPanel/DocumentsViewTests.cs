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
    private const string NewProjectName = "Project1";
    private const string SampleProjectName = "Snowdon Towers Sample Architectural.rvt";

    private readonly TestEmulator _emulator = new();

    private DesktopSession Session => _emulator.Session;

    private ControlPanelWindow Window => _emulator.GetService<ControlPanelWindow>();

    public ValueTask DisposeAsync()
    {
        return _emulator.DisposeAsync();
    }

    [Test]
    public async Task ProjectTile_Click_OpensAndActivatesProject()
    {
        // Arrange
        Window.ShowTab("Documents");

        // Act
        Window.ClickButton("Create New Project");
        var headerOfNewProject = GetHeaderTexts();
        var openNames = Session.Addin.Revit.Session.Documents.Select(static document => document.Name).ToArray();
        Window.ClickButton(SampleProjectName);
        var headerOfSampleProject = GetHeaderTexts();
        var texts = Window.Texts;
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(headerOfNewProject).IsEqualTo((NewProjectName, "Active document, empty project", "Open, change, and save models as in Revit"));
            await Assert.That(headerOfSampleProject).IsEqualTo((SampleProjectName, "Active document, 5,000 elements", "Open, change, and save models as in Revit"));
            await Assert.That(openNames).IsEquivalentTo([SampleProjectName, NewProjectName], CollectionOrdering.Matching);
            await Assert.That(Session.Addin.Revit.Session.ActiveDocument?.Name).IsEqualTo(SampleProjectName);
            await Assert.That(texts).Contains("5,000 elements, active").And.Contains("Empty project");
        }
    }

    [Test]
    public async Task CloseButton_Click_ActivatesOtherProjectAndFocusesTile()
    {
        // Arrange
        Window.ShowTab("Documents");
        Window.ClickButton("Create New Project");

        // Act
        Window.ClickButton($"Close {NewProjectName}");
        var title = Window.Header.Title;
        var focusedName = ControlPanelExtensions.GetName((Control)Window.FocusManager!.GetFocusedElement()!);
        Window.Press(PhysicalKey.Enter);
        var titleAfterEnterKey = Window.Header.Title;
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(title).IsEqualTo(SampleProjectName);
            await Assert.That(focusedName).IsEqualTo("Create New Project");
            await Assert.That(titleAfterEnterKey).IsEqualTo(NewProjectName);
        }
    }

    [Test]
    public async Task CloseButton_LastProject_DisablesActionsUntilProjectOpens()
    {
        // Arrange
        string[] actionNames = ["Select Next", "Select Doors", "Delete", "Renumber", "Undo", "Save", "Export"];
        Window.ShowTab("Documents");

        // Act
        Window.ClickButton($"Close {SampleProjectName}");
        var header = GetHeaderTexts();
        var enabledActionsOfClosedProject = GetEnabledActions();
        Window.ClickButton("Open Sample Project");
        var enabledActions = GetEnabledActions();
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(header).IsEqualTo(("No open documents", null, "Open the sample project or create a new one"));
            await Assert.That(enabledActionsOfClosedProject).IsEmpty();
            await Assert.That(enabledActions).IsEquivalentTo(["Select Next", "Select Doors", "Renumber", "Save", "Save", "Export"]);
            await Assert.That(Session.Addin.Revit.IsDocumentOpen).IsTrue();
        }

        string[] GetEnabledActions() => [.. Window.FindVisible<Button>().Where(button => button.IsEffectivelyEnabled && actionNames.Contains(button.Content)).Select(static button => $"{button.Content}")];
    }

    [Test]
    public async Task Size_ClickAndArrowKeys_StartRevitAgain()
    {
        // Arrange
        var revit = Session.Addin.Revit;
        Window.ShowTab("Documents");
        Window.ClickButton("Create New Project");

        // Act
        Window.ClickOption("Size", "Empty project");
        var emptyProject = (Session.Addin.Revit.ModelSize, GetHeaderTexts().State);
        var canSelectDoors = Window.FindButton("Select Doors").IsEffectivelyEnabled;
        var canRenumberDoors = Window.FindButton("Renumber").IsEffectivelyEnabled;
        var canSelectNext = Window.FindButton("Select Next").IsEffectivelyEnabled;
        Window.Press(PhysicalKey.ArrowRight);
        var mediumProject = (Session.Addin.Revit.ModelSize, GetHeaderTexts().State);
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(Session.Addin.Revit).IsNotSameReferenceAs(revit);
            await Assert.That(Session.Addin.Revit.Session.RevitVersion).IsEqualTo(revit.Session.RevitVersion);
            await Assert.That(emptyProject).IsEqualTo((ModelSize.Empty, "Active document, empty project"));
            await Assert.That(mediumProject).IsEqualTo((ModelSize.Medium, "Active document, 5,000 elements"));
            await Assert.That((canSelectDoors, canRenumberDoors, canSelectNext)).IsEqualTo((false, false, true));
            await Assert.That(Session.Addin.Revit.Session.Documents).HasSingleItem();
        }
    }

    [Test]
    public async Task Size_ClickWithControlKeyOnSelectedTile_ChangesNothing()
    {
        // Arrange
        var revit = Session.Addin.Revit;
        Window.ShowTab("Documents");

        // Act
        Window.ClickOption("Size", "Medium project", RawInputModifiers.Control);
        var selectedOption = Window.GetVisibleOption("Size");
        Window.Close();

        // Assert
        await Assert.That(selectedOption).IsEqualTo("Medium project");
        await Assert.That(Session.Addin.Revit).IsSameReferenceAs(revit);
    }

    [Test]
    public async Task Units_Click_RemainAfterRestart()
    {
        // Arrange
        Window.ShowTab("Documents");

        // Act
        Window.ClickOption("Units", "Imperial");
        var units = Session.Addin.Revit.Session.Document!.Units;
        Window.ClickOption("Size", "Empty project");
        var unitsAfterRestart = Session.Addin.Revit.Session.Document!.Units;
        var selectedOption = Window.GetVisibleOption("Units");
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(units).IsSameReferenceAs(ProjectUnits.Imperial);
            await Assert.That(unitsAfterRestart).IsSameReferenceAs(ProjectUnits.Imperial);
            await Assert.That(selectedOption).IsEqualTo("Imperial");
        }
    }

    [Test]
    public async Task Elements_SelectDeleteAndUndo_FollowRevit()
    {
        // Arrange
        Window.ShowTab("Documents");
        var document = Session.Addin.Revit.Session.Document!;

        // Act
        Window.ClickButton("Select Next");
        Window.ClickButton("Select Next");
        var selectionText = GetDescription("Delete selection");
        Window.ClickButton("Delete");
        var textsAfterDeletion = (GetDescription("Delete selection"), GetDescription("Undo"));
        var elementAfterDeletion = document.FindElement(350211);
        var canDelete = Window.FindButton("Delete").IsEffectivelyEnabled;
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
            await Assert.That(textAfterUndo).IsEqualTo("No changes");
            await Assert.That(canUndo).IsFalse();
            await Assert.That(document.FindElement(350211)).IsNotNull();
        }
    }

    [Test]
    public async Task SelectDoors_Click_SelectsDoorsOfOneLevel()
    {
        // Arrange
        Window.ShowTab("Documents");

        // Act
        Window.ClickButton("Select Doors");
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
        var document = Session.Addin.Revit.Session.Document!;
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
        var markAfterRejection = Session.Addin.Revit.Session.Document!.FindElement(350211)!.Mark;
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
            await Assert.That(Session.Addin.Revit.Session.Document!.FindElement(350211)!.Mark).IsEqualTo("101");
        }
    }

    [Test]
    [Arguments("Save", "DocumentSaving", "DocumentSaved", "Succeeded")]
    [Arguments("Canceled save", "DocumentSaving", "DocumentSaved", "Cancelled")]
    [Arguments("Failed export", "FileExporting", "FileExported", "Failed")]
    public async Task EventsRow_Click_RaisesEventsWithStatus(string rowName, string expectedFirstEvent, string expectedLastEvent, string expectedStatus, CancellationToken cancellationToken)
    {
        // Arrange
        var contracts = Session.Addin.CreateCommandContracts();
        var events = await RecordEventsAsync(contracts.Events!, cancellationToken);
        Window.ShowTab("Documents");

        // Act
        Window.Click(Window.FindVisible<SettingsCard>().Single(card => card.Header as string == rowName).Content as Button ?? throw new InvalidOperationException("The row has no button."));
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
