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

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Contracts.Errors;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Editing;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;
using RevitLookup.Playground.Revit.Model.Units;

namespace RevitLookup.Playground.Revit.ControlPanel.Documents;

/// <summary>
///     Represents the documents in Revit and the actions of a person and of other add-ins.
/// </summary>
internal sealed partial class DocumentsViewModel : ObservableObject, IDisposable
{
    private static readonly SelectionOption EmptySelection = new("None", static _ => []);

    private static readonly SelectionOption[] ElementSelections =
    [
        new("Wall", static document => document.GetElements("Walls").Take(1)),
        new("Door", static document => document.GetElements("Doors").Take(1)),
        new("Room", static document => document.GetElements("Rooms").Take(1)),
        new("Level", static document => document.GetElements("Levels").Take(1)),
        new("Doors of a level", static document => document.GetElements("Doors") is [var firstDoor, ..] doors ? doors.Where(door => door.Level == firstDoor.Level) : [])
    ];

    private static readonly ProjectUnits[] UnitOptions = [ProjectUnits.Metric, ProjectUnits.Imperial];

    private readonly DesktopSession _session;
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();
    private EmulatedAddin _addin;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DocumentsViewModel" /> class.
    /// </summary>
    /// <param name="session">The emulated add-in with its window process.</param>
    /// <param name="randomEvents">The random events that a person raises.</param>
    public DocumentsViewModel(DesktopSession session, RandomEventsViewModel randomEvents)
    {
        _session = session;
        _addin = session.Addin;
        RandomEvents = randomEvents;

        Subscribe();
        Refresh();
        session.Restarted += OnSessionRestarted;
    }

    /// <summary>
    ///     Gets the open projects in the order of their opening.
    /// </summary>
    public ObservableCollection<ProjectViewModel> Projects { get; } = [];

    /// <summary>
    ///     Gets the name of the active document.
    /// </summary>
    [ObservableProperty]
    public partial string Title { get; private set; } = string.Empty;

    /// <summary>
    ///     Gets the text about the size of the active document, or <see langword="null" /> if no document is open.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveDocument), nameof(Description))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(ExportCommand))]
    public partial string? StateText { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether a document is active.
    /// </summary>
    public bool HasActiveDocument => StateText is not null;

    /// <summary>
    ///     Gets the purpose of the documents.
    /// </summary>
    public string Description => HasActiveDocument ? "Open, change, and save models as in Revit" : "Open a project to inspect its elements";

    /// <summary>
    ///     Gets the sizes of a project that a person can open.
    /// </summary>
    public IReadOnlyList<ModelSize> ModelSizes { get; } = Enum.GetValues<ModelSize>();

    /// <summary>
    ///     Gets or sets the index of the units of the active document in the order metric, imperial.
    /// </summary>
    /// <value>The value is the index of the metric units of a new project if no document is open.</value>
    /// <remarks>A control without a selected item sends -1. This value doesn't change the units.</remarks>
    public int UnitsIndex
    {
        get => UnitOptions.IndexOf(_addin.Revit.Session.ActiveDocument?.Units ?? ProjectUnits.Metric);
        set
        {
            if (value >= 0)
            {
                _addin.Revit.ChangeUnits(UnitOptions[value]);
            }
        }
    }

    /// <summary>
    ///     Gets a value indicating whether the active document contains doors.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RenumberDoorsCommand))]
    public partial bool HasDoors { get; private set; }

    /// <summary>
    ///     Gets the options for the selected elements that the active document contains.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<SelectionOption> Selections { get; private set; } = [EmptySelection];

    /// <summary>
    ///     Gets or sets the option of <see cref="SelectedElements" />.
    /// </summary>
    /// <value>The value is <see langword="null" /> if RevitLookup selected other elements.</value>
    [ObservableProperty]
    public partial SelectionOption? Selection { get; set; }

    /// <summary>
    ///     Gets the selected elements.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectionText))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectionCommand))]
    public partial IReadOnlyList<SampleElement> SelectedElements { get; private set; } = [];

    /// <summary>
    ///     Gets the text about the selection.
    /// </summary>
    public string SelectionText => SelectedElements switch
    {
        [] => "No selected elements",
        [var element] => $"{element.Category.Name}: {element.Name}, ID {element.Id}",
        [var element, ..] => $"{element.Category.Name}: {SelectedElements.Count} elements"
    };

    /// <summary>
    ///     Gets the name of the change that a person can undo, or <see langword="null" /> if the active document has no changes.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LastChangeText))]
    [NotifyCanExecuteChangedFor(nameof(UndoCommand))]
    public partial string? LastChangeName { get; private set; }

    /// <summary>
    ///     Gets the text about the change that a person can undo.
    /// </summary>
    public string LastChangeText => LastChangeName is null ? "No changes" : $"Last change: {LastChangeName}";

    /// <summary>
    ///     Gets the message about the last rejected transaction, or <see langword="null" /> if Revit committed it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRejection))]
    public partial string? RejectionMessage { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether Revit rejected the last transaction.
    /// </summary>
    public bool HasRejection => RejectionMessage is not null;

    /// <summary>
    ///     Gets the random events that a person raises.
    /// </summary>
    public RandomEventsViewModel RandomEvents { get; }

    private bool CanDeleteSelection => SelectedElements.Count > 0;

    private bool CanUndo => LastChangeName is not null;

    /// <inheritdoc />
    public void Dispose()
    {
        _session.Restarted -= OnSessionRestarted;
        Unsubscribe();
    }

    partial void OnSelectionChanged(SelectionOption? value)
    {
        if (value is null || _addin.Revit.Session.ActiveDocument is not { } document)
        {
            return;
        }

        var elements = _addin.Revit.Run(() => value.Find(document).ToArray());

        if (!elements.SequenceEqual(SelectedElements))
        {
            _addin.Selection.Select(elements);
        }
    }

    [RelayCommand]
    private void OpenProject(ModelSize size)
    {
        _addin.Revit.OpenDocument(size);
    }

    [RelayCommand]
    private void ActivateProject(ProjectViewModel project)
    {
        _addin.Revit.ActivateDocument(project.Document);
    }

    [RelayCommand]
    private void CloseProject(ProjectViewModel project)
    {
        _addin.Revit.CloseDocument(project.Document);
    }

    [RelayCommand]
    private void CloseRejection()
    {
        RejectionMessage = null;
    }

    [RelayCommand(CanExecute = nameof(CanDeleteSelection))]
    private void DeleteSelection()
    {
        Commit(() => ModelCommands.Delete(_addin.Revit, _addin.Selection.SelectedElements));
    }

    [RelayCommand(CanExecute = nameof(HasDoors))]
    private void RenumberDoors()
    {
        Commit(() => ModelCommands.RenumberDoors(_addin.Revit));
    }

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo()
    {
        _addin.Revit.Undo();
    }

    [RelayCommand(CanExecute = nameof(HasActiveDocument))]
    private void Save()
    {
        _addin.Events.SaveDocument(_addin.Revit.Settings.ShouldCancelSaves);
    }

    [RelayCommand(CanExecute = nameof(HasActiveDocument))]
    private void Export()
    {
        _addin.Events.ExportView(_addin.Revit.Settings.ShouldFailExports);
    }

    private void Commit(Action transaction)
    {
        RejectionMessage = null;

        try
        {
            transaction();
        }
        catch (ContractException exception) when (exception.Error is RevitRejectedError error)
        {
            RejectionMessage = string.Join(Environment.NewLine, error.Messages);
        }
    }

    private void OnSessionRestarted(object? sender, EventArgs eventArgs)
    {
        Unsubscribe();
        _addin = _session.Addin;
        RejectionMessage = null;
        Subscribe();
        Refresh();
    }

    private void OnRevitChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => Refresh(), state: null);
    }

    private void Subscribe()
    {
        _addin.Revit.StateChanged += OnRevitChanged;
        _addin.Revit.TransactionCommitted += OnRevitChanged;
        _addin.Selection.Changed += OnRevitChanged;
    }

    private void Unsubscribe()
    {
        _addin.Revit.StateChanged -= OnRevitChanged;
        _addin.Revit.TransactionCommitted -= OnRevitChanged;
        _addin.Selection.Changed -= OnRevitChanged;
    }

    private void Refresh()
    {
        var session = _addin.Revit.Session;
        RefreshProjects(session);

        var activeProject = Projects.FirstOrDefault(static project => project.IsActive);
        Title = activeProject?.Name ?? "No open documents";
        StateText = activeProject switch
        {
            null => null,
            { Size: ModelSize.Empty } => "Active document, empty project",
            _ => $"Active document, {activeProject.SizeText}"
        };

        OnPropertyChanged(nameof(UnitsIndex));
        HasDoors = activeProject is { Size: not ModelSize.Empty };
        RefreshSelection();
        LastChangeName = _addin.Revit.LastTransactionName;
    }

    private void RefreshProjects(SampleSession session)
    {
        var documents = session.Documents;

        foreach (var closedProject in Projects.Where(project => !documents.Contains(project.Document)).ToArray())
        {
            Projects.Remove(closedProject);
        }

        foreach (var document in documents.Skip(Projects.Count))
        {
            Projects.Add(new ProjectViewModel(document));
        }

        foreach (var project in Projects)
        {
            project.IsActive = project.Document == session.ActiveDocument;
        }
    }

    private void RefreshSelection()
    {
        SelectedElements = _addin.Selection.SelectedElements;

        var (options, selectedOption) = _addin.Revit.Run(() =>
        {
            if (_addin.Revit.Session.ActiveDocument is not { } document)
            {
                return ([EmptySelection], EmptySelection);
            }

            SelectionOption[] availableOptions = [EmptySelection, .. ElementSelections.Where(option => option.Find(document).Any())];

            return (availableOptions, availableOptions.FirstOrDefault(option => option.Find(document).SequenceEqual(SelectedElements)));
        });

        if (!options.SequenceEqual(Selections))
        {
            Selections = options;
        }

        Selection = selectedOption;
    }
}
