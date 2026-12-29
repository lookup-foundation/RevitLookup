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
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.Playground.Revit.RevitApi;

namespace RevitLookup.Playground.Revit.Sessions;

/// <summary>
///     Represents a running Revit with the state that a developer changes.
/// </summary>
/// <remarks>A developer and the requests of the clients use the instance at the same time.</remarks>
internal sealed class EmulatedRevit
{
    private readonly Lock _lock = new();
    private readonly List<ModelTransaction> _transactions = [];
    private TaskCompletionSource _ready = CreateReadySource(isReady: true);

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedRevit" /> class.
    /// </summary>
    /// <param name="version">The year in the name of the version.</param>
    /// <param name="modelSize">The size of the document.</param>
    public EmulatedRevit(int version, ModelSize modelSize)
    {
        ModelSize = modelSize;
        Catalog = new ApiCatalog(version);
        Session = new SampleSession(version, modelSize, Catalog);
    }

    /// <summary>
    ///     An event that is raised when a document opens or closes, when Revit starts or stops processing the requests, and when the theme changes.
    /// </summary>
    public event EventHandler? StateChanged;

    /// <summary>
    ///     An event that is raised when the document changes.
    /// </summary>
    public event EventHandler<ModelTransaction>? TransactionCommitted;

    /// <summary>
    ///     An event that is raised for each open document when its units change.
    /// </summary>
    public event EventHandler<SampleDocument>? UnitsChanged;

    /// <summary>
    ///     Gets the size of the document.
    /// </summary>
    public ModelSize ModelSize { get; }

    /// <summary>
    ///     Gets the Revit API of the version.
    /// </summary>
    public ApiCatalog Catalog { get; }

    /// <summary>
    ///     Gets the application and its document.
    /// </summary>
    public SampleSession Session { get; }

    /// <summary>
    ///     Gets or sets the time before Revit processes a request.
    /// </summary>
    public TimeSpan Delay { get; set; }

    /// <summary>
    ///     Gets or sets the times of slow members by their names.
    /// </summary>
    /// <remarks>Revit processes no other request while it reads a member.</remarks>
    public IReadOnlyDictionary<string, TimeSpan> MemberDurations { get; set; } = ReadOnlyDictionary<string, TimeSpan>.Empty;

    /// <summary>
    ///     Gets or sets a value indicating whether Revit rolls back each transaction.
    /// </summary>
    public bool ShouldRejectTransactions { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether Revit throws an exception when a client opens an element.
    /// </summary>
    public bool ShouldFailReading { get; set; }

    /// <summary>
    ///     Gets or sets the elements whose opening throws an exception.
    /// </summary>
    public IReadOnlyCollection<SampleElement> UnreadableElements { get; set; } = [];

    /// <summary>
    ///     Gets or sets a value indicating whether the drawing of each shape in the views fails.
    /// </summary>
    public bool ShouldFailDrawing
    {
        get;
        set => ChangeState(ref field, value);
    }

    /// <summary>
    ///     Gets or sets a value indicating whether a dialog blocks Revit.
    /// </summary>
    public bool IsDialogOpen
    {
        get;
        set => ChangeState(ref field, value);
    }

    /// <summary>
    ///     Gets or sets a value indicating whether a command of Revit is active.
    /// </summary>
    public bool IsCommandActive
    {
        get;
        set => ChangeState(ref field, value);
    }

    /// <summary>
    ///     Gets or sets the theme in the options of Revit.
    /// </summary>
    public ThemeOption ThemeOption
    {
        get;
        set => ChangeState(ref field, value);
    }

    /// <summary>
    ///     Gets or sets the theme of the operating system.
    /// </summary>
    public RevitTheme SystemTheme
    {
        get;
        set => ChangeState(ref field, value);
    }

    /// <summary>
    ///     Gets the theme of the user interface.
    /// </summary>
    public RevitTheme Theme => ThemeOption switch
    {
        ThemeOption.Light => RevitTheme.Light,
        ThemeOption.Dark => RevitTheme.Dark,
        _ => SystemTheme
    };

    /// <summary>
    ///     Gets or sets the units of the documents.
    /// </summary>
    /// <remarks>A change is a transaction of a person. The emulated Revit doesn't roll it back.</remarks>
    public ProjectUnits Units
    {
        get => Session.Units;
        set
        {
            lock (_lock)
            {
                if (Session.Units == value)
                {
                    return;
                }

                Session.Units = value;

                foreach (var document in Session.Documents)
                {
                    ReportChange(new ModelTransaction { Name = "Project Units" });
                    UnitsChanged?.Invoke(this, document);
                }
            }
        }
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the document is open.
    /// </summary>
    public bool IsDocumentOpen
    {
        get => Session.Document is not null;
        set => ChangeDocuments(value, () => IsDocumentOpen, Session.OpenDocument, Session.CloseDocument);
    }

    /// <summary>
    ///     Gets or sets a value indicating whether a new project is open together with the document.
    /// </summary>
    public bool IsNewProjectOpen
    {
        get => Session.NewProject is not null;
        set => ChangeDocuments(value, () => IsNewProjectOpen, Session.OpenNewProject, Session.CloseNewProject);
    }

    /// <summary>
    ///     Gets a value indicating whether <see cref="Undo" /> restores the document.
    /// </summary>
    public bool CanUndo
    {
        get
        {
            lock (_lock)
            {
                return _transactions.Count > 0;
            }
        }
    }

    /// <summary>
    ///     Gets what blocks the requests, or <see langword="null" /> if Revit processes them.
    /// </summary>
    public WaitReason? WaitReason => IsDialogOpen ? Contracts.Sessions.WaitReason.DialogOpen : IsCommandActive ? Contracts.Sessions.WaitReason.CommandActive : null;

    /// <summary>
    ///     Gets a task that completes when Revit processes the requests.
    /// </summary>
    public Task Ready
    {
        get
        {
            lock (_lock)
            {
                return _ready.Task;
            }
        }
    }

    /// <summary>
    ///     Reads or changes the document while no other thread uses it.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="function">The function that uses the document.</param>
    /// <returns>The result of the function.</returns>
    public TResult Run<TResult>(Func<TResult> function)
    {
        lock (_lock)
        {
            return function();
        }
    }

    /// <summary>
    ///     Changes the document in a transaction.
    /// </summary>
    /// <param name="change">The function that changes the document and describes the change.</param>
    /// <returns>The committed transaction.</returns>
    /// <exception cref="ContractException">Revit rolls back the transactions.</exception>
    public ModelTransaction Commit(Func<ModelTransaction> change)
    {
        lock (_lock)
        {
            if (ShouldRejectTransactions)
            {
                throw new ContractException(new RevitRejectedError { Messages = ["Can't keep elements joined."] });
            }

            var transaction = change();

            // The previous transactions restore only the document that they changed
            if (transaction.Undo is null)
            {
                _transactions.Clear();
            }
            else
            {
                _transactions.Add(transaction);
            }

            ReportChange(transaction);

            return transaction;
        }
    }

    /// <summary>
    ///     Undoes the last transaction.
    /// </summary>
    /// <remarks>The method does nothing if a person can't undo the last change.</remarks>
    public void Undo()
    {
        lock (_lock)
        {
            if (_transactions is not [.., var transaction])
            {
                return;
            }

            _transactions.RemoveAt(_transactions.Count - 1);
            transaction.Undo!.Invoke();
            ReportChange(new ModelTransaction { Name = transaction.Name, AddedElements = transaction.DeletedElements, ModifiedElements = transaction.ModifiedElements, IsUndone = true });
        }
    }

    /// <summary>
    ///     Reports a change of the document that Revit doesn't reject, for example an undone transaction.
    /// </summary>
    /// <param name="transaction">The description of the change.</param>
    public void ReportChange(ModelTransaction transaction)
    {
        TransactionCommitted?.Invoke(this, transaction);
    }

    private void ChangeDocuments(bool shouldBeOpen, Func<bool> isOpen, Action open, Action close)
    {
        lock (_lock)
        {
            if (shouldBeOpen == isOpen.Invoke())
            {
                return;
            }

            (shouldBeOpen ? open : close).Invoke();
            _transactions.RemoveAll(static transaction => transaction.DeletedElements.Concat(transaction.ModifiedElements).Any(static element => element.Document.Host.IsClosed));
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void ChangeState<TValue>(ref TValue field, TValue value)
    {
        lock (_lock)
        {
            if (EqualityComparer<TValue>.Default.Equals(field, value))
            {
                return;
            }

            field = value;

            if (WaitReason is null)
            {
                _ready.TrySetResult();
            }
            else if (_ready.Task.IsCompleted)
            {
                _ready = CreateReadySource(isReady: false);
            }

            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private static TaskCompletionSource CreateReadySource(bool isReady)
    {
        var source = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (isReady)
        {
            source.SetResult();
        }

        return source;
    }
}
