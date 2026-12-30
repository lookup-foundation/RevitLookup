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

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Selection;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Editing;
using RevitLookup.Playground.Revit.Events;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Model.Units;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Represents the documents in Revit and the actions of a person and of other add-ins.
/// </summary>
internal sealed partial class DocumentViewModel : ObservableObject, IDisposable
{
    /// <summary>
    ///     The seed of the random events.
    /// </summary>
    /// <remarks>With a constant seed, a defect of the window repeats after a restart of the emulator.</remarks>
    private const int EventSeed = 1;

    private static readonly string[] SelectableCategories = ["Walls", "Doors", "Rooms", "Levels"];

    private static readonly ProjectUnits[] UnitOptions = [ProjectUnits.Metric, ProjectUnits.Imperial];

    private readonly DesktopSession _session;
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();
    private EmulatedAddin _addin;
    private EventGenerator _eventGenerator;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DocumentViewModel" /> class.
    /// </summary>
    /// <param name="session">The emulated add-in with its window process.</param>
    public DocumentViewModel(DesktopSession session)
    {
        _session = session;
        _addin = session.Addin;
        _eventGenerator = CreateEventGenerator();

        Subscribe();
        Refresh();
        session.Restarted += OnSessionRestarted;
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the document is open.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SelectNextElementCommand), nameof(SaveCommand), nameof(CancelSaveCommand), nameof(FailExportCommand))]
    public partial bool IsDocumentOpen { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether a new project is open together with the document.
    /// </summary>
    [ObservableProperty]
    public partial bool IsNewProjectOpen { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the new project is the active document.
    /// </summary>
    [ObservableProperty]
    public partial bool IsNewProjectActive { get; set; }

    /// <summary>
    ///     Gets or sets the index of the units of the documents in the order metric, imperial.
    /// </summary>
    /// <remarks>A control without a selected item sends -1. This value doesn't change the units.</remarks>
    public int UnitsIndex
    {
        get => UnitOptions.IndexOf(_addin.Revit.Units);
        set
        {
            if (value >= 0)
            {
                _addin.Revit.Units = UnitOptions[value];
            }
        }
    }

    /// <summary>
    ///     Gets a value indicating whether the open document contains doors.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SelectDoorsCommand), nameof(RenumberDoorsCommand))]
    public partial bool HasDoors { get; private set; }

    /// <summary>
    ///     Gets the selected elements.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectionText))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectionCommand))]
    public partial IReadOnlyList<SampleElement> SelectedElements { get; private set; } = [];

    /// <summary>
    ///     Gets a value indicating whether a person can undo the last change of the document.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UndoCommand))]
    public partial bool CanUndo { get; private set; }

    /// <summary>
    ///     Gets the kind of the object that the window asks a person to pick, or <see langword="null" /> if no pick is active.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPickActive), nameof(PickText))]
    [NotifyCanExecuteChangedFor(nameof(PickCommand), nameof(CancelPickCommand))]
    public partial PickKind? ActivePickKind { get; private set; }

    /// <summary>
    ///     Gets the message about the last rejected transaction, or <see langword="null" /> if Revit committed it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRejection))]
    public partial string? RejectionMessage { get; private set; }

    /// <summary>
    ///     Gets the numbers of the events that <see cref="RaiseEventsCommand" /> can raise.
    /// </summary>
    public IReadOnlyList<int> EventCounts { get; } = [1, 100, 1_000, 10_000];

    /// <summary>
    ///     Gets or sets the number of the events that <see cref="RaiseEventsCommand" /> raises.
    /// </summary>
    [ObservableProperty]
    public partial int EventCount { get; set; } = 1;

    /// <summary>
    ///     Gets a value indicating whether Revit rejected the last transaction.
    /// </summary>
    public bool HasRejection => RejectionMessage is not null;

    /// <summary>
    ///     Gets a value indicating whether the window asks a person to pick an object.
    /// </summary>
    public bool IsPickActive => ActivePickKind is not null;

    /// <summary>
    ///     Gets the text about the selection.
    /// </summary>
    public string SelectionText => SelectedElements switch
    {
        [] => "The selection is empty.",
        [var element] => $"{element.Category.Name}: {element.Name}, ID {element.Id}",
        [var element, ..] => $"{element.Category.Name}: {SelectedElements.Count} elements"
    };

    /// <summary>
    ///     Gets the text about the active pick.
    /// </summary>
    public string PickText => ActivePickKind switch
    {
        PickKind.Face => "The window is waiting for a face.",
        PickKind.Edge => "The window is waiting for an edge.",
        PickKind.Point => "The window is waiting for a point.",
        PickKind.SubElement => "The window is waiting for a subelement.",
        PickKind.LinkedElement => "The window is waiting for a linked element.",
        _ => "Picks the object that the window asks for."
    };

    private bool CanDeleteSelection => SelectedElements.Count > 0;

    /// <inheritdoc />
    public void Dispose()
    {
        _session.Restarted -= OnSessionRestarted;
        Unsubscribe();
    }

    partial void OnIsDocumentOpenChanged(bool value)
    {
        _addin.Revit.IsDocumentOpen = value;
    }

    partial void OnIsNewProjectOpenChanged(bool value)
    {
        _addin.Revit.IsNewProjectOpen = value;
    }

    partial void OnIsNewProjectActiveChanged(bool value)
    {
        _addin.Revit.IsNewProjectActive = value;
    }

    [RelayCommand]
    private void CloseRejection()
    {
        RejectionMessage = null;
    }

    [RelayCommand(CanExecute = nameof(IsDocumentOpen))]
    private void SelectNextElement()
    {
        if (_addin.Revit.Session.Document is not { } document)
        {
            return;
        }

        var elements = _addin.Revit.Run(() => SelectableCategories.SelectMany(category => document.GetElements(category).Take(1)).ToArray());
        var selectedCategory = _addin.Selection.SelectedElements.FirstOrDefault()?.Category;
        var nextIndex = (Array.FindIndex(elements, element => element.Category == selectedCategory) + 1) % elements.Length;
        _addin.Selection.Select([elements[nextIndex]]);
    }

    [RelayCommand(CanExecute = nameof(HasDoors))]
    private void SelectDoors()
    {
        var doors = _addin.Revit.Run(() => _addin.Revit.Session.Document?.GetElements("Doors").GroupBy(static door => door.Level).FirstOrDefault()?.ToArray() ?? []);
        _addin.Selection.Select(doors);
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

    [RelayCommand(CanExecute = nameof(IsDocumentOpen))]
    private void Save()
    {
        _addin.Events.SaveDocument(isCanceled: false);
    }

    [RelayCommand(CanExecute = nameof(IsDocumentOpen))]
    private void CancelSave()
    {
        _addin.Events.SaveDocument(isCanceled: true);
    }

    [RelayCommand(CanExecute = nameof(IsDocumentOpen))]
    private void FailExport()
    {
        _addin.Events.ExportView(hasFailed: true);
    }

    [RelayCommand]
    private void RaiseEvents()
    {
        var names = _addin.Events.SubscribedNames;

        for (var index = 0; index < EventCount && _eventGenerator.Create(names) is { } randomEvent; index++)
        {
            _addin.Events.Raise(randomEvent);
        }
    }

    [RelayCommand(CanExecute = nameof(IsPickActive))]
    private void Pick()
    {
        _addin.Selection.CompletePick(isCanceled: false);
    }

    [RelayCommand(CanExecute = nameof(IsPickActive))]
    private void CancelPick()
    {
        _addin.Selection.CompletePick(isCanceled: true);
    }

    private EventGenerator CreateEventGenerator()
    {
        return new EventGenerator(_addin.Revit, _addin.Events.ArgumentTypes, EventSeed);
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
        _eventGenerator = CreateEventGenerator();
        RejectionMessage = null;
        Subscribe();
        Refresh();
    }

    private void OnRevitChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => Refresh(), state: null);
    }

    private void OnRevitTransactionCommitted(object? sender, ModelTransaction transaction)
    {
        _synchronizationContext.Post(_ => Refresh(), state: null);
    }

    private void Subscribe()
    {
        _addin.Revit.StateChanged += OnRevitChanged;
        _addin.Revit.TransactionCommitted += OnRevitTransactionCommitted;
        _addin.Selection.Changed += OnRevitChanged;
        _addin.Selection.PickChanged += OnRevitChanged;
    }

    private void Unsubscribe()
    {
        _addin.Revit.StateChanged -= OnRevitChanged;
        _addin.Revit.TransactionCommitted -= OnRevitTransactionCommitted;
        _addin.Selection.Changed -= OnRevitChanged;
        _addin.Selection.PickChanged -= OnRevitChanged;
    }

    private void Refresh()
    {
        IsDocumentOpen = _addin.Revit.IsDocumentOpen;
        IsNewProjectOpen = _addin.Revit.IsNewProjectOpen;
        IsNewProjectActive = _addin.Revit.IsNewProjectActive;
        HasDoors = _addin.Revit is { IsDocumentOpen: true, ModelSize: not ModelSize.Empty };
        CanUndo = _addin.Revit.CanUndo;
        SelectedElements = _addin.Selection.SelectedElements;
        ActivePickKind = _addin.Selection.ActivePickKind;
    }
}
