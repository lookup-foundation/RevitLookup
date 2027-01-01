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
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Units;

namespace RevitLookup.Playground.Revit.Model.Sessions;

/// <summary>
///     Represents a running Revit with the state that a developer changes.
/// </summary>
/// <remarks>A developer and the requests of the clients use the instance at the same time.</remarks>
public sealed class EmulatedRevit
{
    private readonly Lock _lock = new();
    private TaskCompletionSource _ready = CreateReadySource(isReady: true);

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedRevit" /> class.
    /// </summary>
    /// <param name="version">The year in the name of the version.</param>
    /// <param name="timeProvider">The clock that measures the times of the members.</param>
    public EmulatedRevit(int version, TimeProvider timeProvider)
    {
        Session = new SampleSession(version) { TimeProvider = timeProvider };
        Session.CommandPosted += (_, _) => IsCommandActive = true;
    }

    /// <summary>
    ///     An event that is raised when a document opens, closes, or becomes active, when Revit starts or stops processing the requests, and when the theme changes.
    /// </summary>
    public event EventHandler? StateChanged;

    /// <summary>
    ///     An event that is raised when a document changes.
    /// </summary>
    public event EventHandler<TransactionCommittedEventArgs>? TransactionCommitted
    {
        add => Session.TransactionCommitted += value;
        remove => Session.TransactionCommitted -= value;
    }

    /// <summary>
    ///     An event that is raised when the units of a document change.
    /// </summary>
    public event EventHandler<SampleDocumentEventArgs>? UnitsChanged;

    /// <summary>
    ///     Gets the session of the emulated Revit that runs the current thread, or <see langword="null" /> for a thread outside <see cref="Run(Action)" /> and <see cref="Run{TResult}" />.
    /// </summary>
    /// <remarks>The tests start several emulators in one process.</remarks>
    [field: ThreadStatic]
    public static SampleSession? CurrentSession { get; private set; }

    /// <summary>
    ///     Gets the application and its documents.
    /// </summary>
    public SampleSession Session { get; }

    /// <summary>
    ///     Gets or sets the delays, the themes, and the errors.
    /// </summary>
    /// <remarks>A different theme and the error of the drawing wait for the end of the running request. The other settings apply during the request.</remarks>
    public EmulatorSettings Settings
    {
        get => Session.Settings;
        set
        {
            var previousSettings = Session.Settings;
            Session.Settings = value;

            if (value.ShouldFailDrawing && !previousSettings.ShouldFailDrawing)
            {
                DrawShapes();
            }

            if (value.Theme != previousSettings.Theme)
            {
                ChangeTheme();
            }
        }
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
    ///     Gets a value indicating whether <see cref="Undo" /> restores the active document.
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
                return Session.ActiveDocument?.Transactions is [.., var transaction] ? transaction.Name : null;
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
    ///     Changes the document while no other thread uses it.
    /// </summary>
    /// <param name="action">The action that uses the document.</param>
    public void Run(Action action)
    {
        Run(() =>
        {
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
            var previousSession = CurrentSession;
            CurrentSession = Session;

            try
            {
                return function();
            }
            finally
            {
                CurrentSession = previousSession;
            }
        }
    }

    /// <summary>
    ///     Waits for an action of a person during a command, and permits other threads to use the document.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="action">The task that completes after the action.</param>
    /// <returns>The result of the action.</returns>
    /// <exception cref="InvalidOperationException">The calling function runs inside another one, therefore other threads can't use the document.</exception>
    /// <remarks>
    ///     Only a function that <see cref="Run(Action)" />, <see cref="Run{TResult}" />, or <see cref="TryRun" /> runs can call the method.
    ///     The thread waits, because the Revit API returns the picked object from a synchronous method.
    /// </remarks>
    public TResult WaitForPerson<TResult>(Task<TResult> action)
    {
        _lock.Exit();

        try
        {
            if (_lock.IsHeldByCurrentThread)
            {
                throw new InvalidOperationException("A function inside another function of the emulated Revit can't wait for a person, because the document remains locked.");
            }

            return action.GetAwaiter().GetResult();
        }
        finally
        {
            _lock.Enter();
        }
    }

    /// <summary>
    ///     Opens a project with the first name that no open document has, and activates it.
    /// </summary>
    /// <param name="size">The size of the model.</param>
    /// <returns>The document.</returns>
    public SampleDocument OpenDocument(ModelSize size)
    {
        return ChangeDocuments(() => Session.OpenDocument(size));
    }

    /// <summary>
    ///     Opens a project and activates it.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <returns>The document.</returns>
    public SampleDocument OpenDocument(SampleProject project)
    {
        return ChangeDocuments(() => Session.OpenDocument(project));
    }

    /// <summary>
    ///     Activates a document.
    /// </summary>
    /// <param name="document">The open document.</param>
    public void ActivateDocument(SampleDocument document)
    {
        ChangeDocuments(() => Session.ActiveDocument = document);
    }

    /// <summary>
    ///     Closes a document. If the document is active, another one becomes active.
    /// </summary>
    /// <param name="document">The open document.</param>
    public void CloseDocument(SampleDocument document)
    {
        Run(() =>
        {
            Session.CloseDocument(document);
            StateChanged?.Invoke(this, EventArgs.Empty);
        });
    }

    /// <summary>
    ///     Changes the units of the active document as a person does in the dialog Project Units.
    /// </summary>
    /// <param name="units">The units.</param>
    /// <remarks>The emulated Revit doesn't roll the change back.</remarks>
    public void ChangeUnits(ProjectUnits units)
    {
        Run(() =>
        {
            if (Session.ActiveDocument is { Units: var previousUnits } document && previousUnits != units)
            {
                document.Units = units;
                Session.Commit(new ModelTransaction { Name = "Project Units", Document = document, Undo = () => document.Units = previousUnits });
                UnitsChanged?.Invoke(this, new SampleDocumentEventArgs(document));
            }
        });
    }

    /// <summary>
    ///     Undoes the last transaction of the active document.
    /// </summary>
    /// <remarks>The method does nothing if a person can't undo the last change.</remarks>
    public void Undo()
    {
        Run(() =>
        {
            if (Session.ActiveDocument is { Units: var previousUnits, Transactions: [.., var transaction] } document)
            {
                Session.Undo(transaction);

                if (document.Units != previousUnits)
                {
                    UnitsChanged?.Invoke(this, new SampleDocumentEventArgs(document));
                }
            }
        });
    }

    private SampleDocument ChangeDocuments(Func<SampleDocument> change)
    {
        return Run(() =>
        {
            var document = change.Invoke();
            StateChanged?.Invoke(this, EventArgs.Empty);

            return document;
        });
    }

    private void DrawShapes()
    {
        Run(() =>
        {
            foreach (var document in Session.Documents)
            {
                Session.DrawShapes(document.Object);
            }
        });
    }

    private void ChangeTheme()
    {
        Run(() =>
        {
            var hasTheme = EmulatedSession.GetCapabilities(Session.RevitVersion).Contains(RevitCapability.Theme);
            Session.BackgroundColor = hasTheme && Settings.Theme is RevitTheme.Dark ? "#000000" : "#FFFFFF";
            StateChanged?.Invoke(this, EventArgs.Empty);
        });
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

            Run(() => StateChanged?.Invoke(this, EventArgs.Empty));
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
