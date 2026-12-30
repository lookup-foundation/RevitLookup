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

using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Model.Units;

namespace RevitLookup.Playground.Revit.Sessions;

/// <summary>
///     Represents a running Revit with the state that a developer changes.
/// </summary>
/// <remarks>A developer and the requests of the clients use the instance at the same time.</remarks>
internal sealed class EmulatedRevit
{
    private readonly Lock _lock = new();
    private TaskCompletionSource _ready = CreateReadySource(isReady: true);

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedRevit" /> class.
    /// </summary>
    /// <param name="version">The year in the name of the version.</param>
    /// <param name="modelSize">The size of the document.</param>
    /// <param name="timeProvider">The clock that measures the times of the members.</param>
    public EmulatedRevit(int version, ModelSize modelSize, TimeProvider timeProvider)
    {
        ModelSize = modelSize;
        Session = new SampleSession(version, modelSize) { TimeProvider = timeProvider };
        Session.CommandPosted += (_, _) => IsCommandActive = true;
    }

    /// <summary>
    ///     An event that is raised when a document opens or closes, when Revit starts or stops processing the requests, and when the theme changes.
    /// </summary>
    public event EventHandler? StateChanged;

    /// <summary>
    ///     An event that is raised when the document changes.
    /// </summary>
    public event EventHandler<ModelTransaction>? TransactionCommitted
    {
        add => Session.TransactionCommitted += value;
        remove => Session.TransactionCommitted -= value;
    }

    /// <summary>
    ///     An event that is raised for each open document when its units change.
    /// </summary>
    public event EventHandler<SampleDocument>? UnitsChanged;

    /// <summary>
    ///     Gets the size of the document.
    /// </summary>
    public ModelSize ModelSize { get; }

    /// <summary>
    ///     Gets the application and its document.
    /// </summary>
    public SampleSession Session { get; }

    /// <summary>
    ///     Gets or sets the time before Revit processes a request.
    /// </summary>
    public TimeSpan Delay { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the drawing of each shape in the views fails.
    /// </summary>
    public bool ShouldFailDrawing
    {
        get => Session.ShouldFailDrawing;
        set => Run(() =>
        {
            Session.ShouldFailDrawing = value;

            foreach (var document in Session.Documents)
            {
                Session.DrawShapes(document.Object);
            }

            return value;
        });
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
        set => ChangeState(ref field, value, UpdateBackground);
    }

    /// <summary>
    ///     Gets or sets the theme of the operating system.
    /// </summary>
    public RevitTheme SystemTheme
    {
        get;
        set => ChangeState(ref field, value, UpdateBackground);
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
        set => Run(() =>
        {
            if (Session.Units != value)
            {
                Session.Units = value;

                foreach (var document in Session.Documents)
                {
                    Session.Commit(new ModelTransaction { Name = "Project Units", Document = document });
                    UnitsChanged?.Invoke(this, document);
                }
            }

            return value;
        });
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
    ///     Gets or sets a value indicating whether the new project is the active document.
    /// </summary>
    /// <remarks>A closed project can't be active.</remarks>
    public bool IsNewProjectActive
    {
        get => Session.NewProject is { } project && project == Session.ActiveDocument;
        set => Run(() =>
        {
            var previousDocument = Session.ActiveDocument;
            Session.IsNewProjectActive = value && IsNewProjectOpen;

            if (Session.ActiveDocument != previousDocument)
            {
                StateChanged?.Invoke(this, EventArgs.Empty);
            }

            return value;
        });
    }

    /// <summary>
    ///     Gets a value indicating whether <see cref="Undo" /> restores the document.
    /// </summary>
    public bool CanUndo => LastTransactionName is not null;

    /// <summary>
    ///     Gets the name of the transaction that <see cref="Undo" /> reverses, or <see langword="null" /> if a person can't undo the last change.
    /// </summary>
    public string? LastTransactionName
    {
        get
        {
            lock (_lock)
            {
                return Session.Transactions is [.., var transaction] ? transaction.Name : null;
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
    ///     Runs an action if no dialog and no command blocks Revit.
    /// </summary>
    /// <param name="action">The action that uses the document.</param>
    /// <returns><see langword="true" /> if the action ended; otherwise, <see langword="false" />.</returns>
    public bool TryRun(Action action)
    {
        return Run(() =>
        {
            if (WaitReason is not null)
            {
                return false;
            }

            action.Invoke();

            return true;
        });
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
            var previousSession = RevitContext.Session;
            RevitContext.Session = Session;

            try
            {
                return function();
            }
            finally
            {
                RevitContext.Session = previousSession;
            }
        }
    }

    /// <summary>
    ///     Waits for an action of a person during a command, and permits other threads to use the document.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="action">The task that completes after the action.</param>
    /// <returns>The result of the action.</returns>
    /// <remarks>Only a function that <see cref="Run{TResult}" /> or <see cref="TryRun" /> runs can call the method.</remarks>
    public TResult WaitForPerson<TResult>(Task<TResult> action)
    {
        _lock.Exit();

        try
        {
            return action.GetAwaiter().GetResult();
        }
        finally
        {
            _lock.Enter();
        }
    }

    /// <summary>
    ///     Undoes the last transaction.
    /// </summary>
    /// <remarks>The method does nothing if a person can't undo the last change.</remarks>
    public void Undo()
    {
        Run(() =>
        {
            if (Session.Transactions is [.., var transaction])
            {
                Session.Undo(transaction);
            }

            return Session;
        });
    }

    private void ChangeDocuments(bool shouldBeOpen, Func<bool> isOpen, Action open, Action close)
    {
        Run(() =>
        {
            if (shouldBeOpen != isOpen.Invoke())
            {
                (shouldBeOpen ? open : close).Invoke();
                StateChanged?.Invoke(this, EventArgs.Empty);
            }

            return shouldBeOpen;
        });
    }

    // Revit has separate options for the theme of the window and for the theme of the views. The emulated Revit has one option for both
    private void UpdateBackground()
    {
        var hasTheme = EmulatedSession.GetCapabilities(Session.RevitVersion).Contains(RevitCapability.Theme);

        Session.BackgroundColor = hasTheme && Theme is RevitTheme.Dark ? "#000000" : "#FFFFFF";
    }

    private void ChangeState<TValue>(ref TValue field, TValue value, Action? update = null)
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

            Run(() =>
            {
                update?.Invoke();
                StateChanged?.Invoke(this, EventArgs.Empty);

                return _ready;
            });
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
