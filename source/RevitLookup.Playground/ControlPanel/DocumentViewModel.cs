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
using RevitLookup.Playground.Desktop;
using RevitLookup.Playground.Editing;
using RevitLookup.Playground.Model.Elements;

namespace RevitLookup.Playground.ControlPanel;

/// <summary>
///     Represents the document in Revit and the actions of a person and of other add-ins.
/// </summary>
internal sealed partial class DocumentViewModel : ObservableObject, IDisposable
{
    /// <summary>
    ///     The number of the events that the command raises at once.
    /// </summary>
    private const int IdlingEventCount = 1_000;

    private static readonly string[] SelectableCategories = ["Walls", "Doors", "Rooms", "Levels"];

    private readonly DesktopSession _session;
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();
    private EmulatedAddin _addin;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DocumentViewModel" /> class.
    /// </summary>
    /// <param name="session">The emulated add-in with its window process.</param>
    public DocumentViewModel(DesktopSession session)
    {
        _session = session;
        _addin = session.Addin;

        Subscribe();
        Refresh();
        session.Restarted += OnSessionRestarted;
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the document is open.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SelectNextElementCommand), nameof(RenumberDoorsCommand), nameof(SaveCommand), nameof(CancelSaveCommand), nameof(FailExportCommand))]
    public partial bool IsDocumentOpen { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether Revit rolls back each transaction.
    /// </summary>
    [ObservableProperty]
    public partial bool ShouldRejectTransactions { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the drawing of each shape in the views fails.
    /// </summary>
    [ObservableProperty]
    public partial bool ShouldFailDrawing { get; set; }

    /// <summary>
    ///     Gets the selected element, or <see langword="null" /> if the selection is empty.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectionText))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectionCommand))]
    public partial SampleElement? SelectedElement { get; private set; }

    /// <summary>
    ///     Gets the kind of the object that the window asks a person to pick, or <see langword="null" /> if no pick is active.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPickActive), nameof(PickText))]
    public partial PickKind? ActivePickKind { get; private set; }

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
    ///     Gets a value indicating whether the window asks a person to pick an object.
    /// </summary>
    public bool IsPickActive => ActivePickKind is not null;

    /// <summary>
    ///     Gets the text about the selection.
    /// </summary>
    public string SelectionText => SelectedElement is { } element ? $"{element.Category.Name}: {element.Name}, ID {element.Id}" : "The selection is empty.";

    /// <summary>
    ///     Gets the text about the active pick.
    /// </summary>
    public string PickText => ActivePickKind switch
    {
        PickKind.Face => "The window waits for a face.",
        PickKind.Edge => "The window waits for an edge.",
        PickKind.Point => "The window waits for a point.",
        PickKind.SubElement => "The window waits for a subelement.",
        PickKind.LinkedElement => "The window waits for an element of a link.",
        _ => string.Empty
    };

    private bool CanDeleteSelection => SelectedElement is not null;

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

    partial void OnShouldRejectTransactionsChanged(bool value)
    {
        _addin.Revit.ShouldRejectTransactions = value;
        RejectionMessage = null;
    }

    partial void OnShouldFailDrawingChanged(bool value)
    {
        _addin.Revit.ShouldFailDrawing = value;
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

    [RelayCommand(CanExecute = nameof(CanDeleteSelection))]
    private void DeleteSelection()
    {
        Commit(() => EmulatedEditing.Delete(_addin.Revit, _addin.Selection.SelectedElements));
    }

    [RelayCommand(CanExecute = nameof(IsDocumentOpen))]
    private void RenumberDoors()
    {
        Commit(() => DoorRenumbering.Run(_addin.Revit));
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
    private void Idle()
    {
        _addin.Events.Idle(IdlingEventCount);
    }

    [RelayCommand]
    private void Pick()
    {
        _addin.Selection.CompletePick(isCanceled: false);
    }

    [RelayCommand]
    private void CancelPick()
    {
        _addin.Selection.CompletePick(isCanceled: true);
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
        Subscribe();
        Refresh();
    }

    private void OnRevitChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => Refresh(), state: null);
    }

    private void OnSelectionChanged(object? sender, SelectionState state)
    {
        _synchronizationContext.Post(_ => Refresh(), state: null);
    }

    private void Subscribe()
    {
        _addin.Revit.StateChanged += OnRevitChanged;
        _addin.Selection.Changed += OnSelectionChanged;
        _addin.Selection.PickChanged += OnRevitChanged;
    }

    private void Unsubscribe()
    {
        _addin.Revit.StateChanged -= OnRevitChanged;
        _addin.Selection.Changed -= OnSelectionChanged;
        _addin.Selection.PickChanged -= OnRevitChanged;
    }

    private void Refresh()
    {
        IsDocumentOpen = _addin.Revit.IsDocumentOpen;
        ShouldRejectTransactions = _addin.Revit.ShouldRejectTransactions;
        ShouldFailDrawing = _addin.Revit.ShouldFailDrawing;
        SelectedElement = _addin.Selection.SelectedElements.FirstOrDefault();
        ActivePickKind = _addin.Selection.ActivePickKind;
    }
}
