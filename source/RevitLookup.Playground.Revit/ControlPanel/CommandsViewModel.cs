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
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Contracts.Desktop;
using RevitLookup.Contracts.Selection;
using RevitLookup.Playground.Revit.Desktop;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Represents the commands of RevitLookup on the ribbon and the window process that they start.
/// </summary>
internal sealed partial class CommandsViewModel : ObservableObject, IDisposable
{
    private readonly DesktopSession _session;
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();

    /// <summary>
    ///     Initializes a new instance of the <see cref="CommandsViewModel" /> class.
    /// </summary>
    /// <param name="session">The emulated add-in with its window process.</param>
    public CommandsViewModel(DesktopSession session)
    {
        _session = session;
        SelectedPick = Picks[0];

        session.Restarted += OnSessionRestarted;
        session.Failed += OnSessionFailed;
    }

    /// <summary>
    ///     Gets the commands that open a picked object.
    /// </summary>
    public IReadOnlyList<PickOption> Picks { get; } =
    [
        new(PickKind.Face) { ObjectName = "Face", Icon = Symbol.Square, Description = "Select a face in the view to see its properties and methods." },
        new(PickKind.Edge) { ObjectName = "Edge", Icon = Symbol.Line, Description = "Select an edge in the view to see its properties and methods." },
        new(PickKind.Point) { ObjectName = "Point", Icon = Symbol.Location, Description = "Select a point on an element to see its coordinates." },
        new(PickKind.SubElement) { ObjectName = "Subelement", Icon = Symbol.SquaresNested, Description = "Select a subelement in the view to see its properties and methods." },
        new(PickKind.LinkedElement) { ObjectName = "Linked Element", Icon = Symbol.Link, Description = "Select a linked element to see its properties and methods." }
    ];

    /// <summary>
    ///     Gets or sets the command that <see cref="PickCommand" /> runs.
    /// </summary>
    [ObservableProperty]
    public partial PickOption SelectedPick { get; set; }

    /// <summary>
    ///     Gets the identifier of the window process, or <see langword="null" /> if no command started it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProcessText))]
    [NotifyCanExecuteChangedFor(nameof(CrashWindowCommand))]
    public partial int? ProcessId { get; private set; }

    /// <summary>
    ///     Gets the message about the last failure of the window process, or <see langword="null" /> if the last command succeeded.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFailed))]
    public partial string? FailureMessage { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the window process failed.
    /// </summary>
    public bool HasFailed => FailureMessage is not null;

    /// <summary>
    ///     Gets the text about the identifier of the window process.
    /// </summary>
    public string ProcessText => ProcessId is null ? "The next command starts the window process." : "Attach the debugger to this process.";

    private bool CanCrashWindow => ProcessId is not null;

    /// <inheritdoc />
    public void Dispose()
    {
        _session.Restarted -= OnSessionRestarted;
        _session.Failed -= OnSessionFailed;
    }

    [RelayCommand]
    private Task OpenWindowAsync(CancellationToken cancellationToken)
    {
        return OpenAsync([], cancellationToken);
    }

    [RelayCommand]
    private Task OpenSelectionAsync(CancellationToken cancellationToken)
    {
        return _session.Addin.Selection.SelectedElements is { Count: > 0 } selectedElements ? OpenAsync([.. selectedElements.Select(static element => element.Object)], cancellationToken) : OpenActiveViewAsync(cancellationToken);
    }

    [RelayCommand]
    private Task OpenActiveViewAsync(CancellationToken cancellationToken)
    {
        return OpenAsync(_session.Addin.Revit.Session.Document is { } document ? [document.ActiveView.Object] : [], cancellationToken);
    }

    [RelayCommand]
    private Task OpenDocumentAsync(CancellationToken cancellationToken)
    {
        return OpenAsync(_session.Addin.Revit.Session.Document is { } document ? [document.Object] : [], cancellationToken);
    }

    [RelayCommand]
    private Task PickAsync(CancellationToken cancellationToken)
    {
        return RunAsync(_session.OpenPickedObjectAsync(SelectedPick.Kind, cancellationToken));
    }

    [RelayCommand(CanExecute = nameof(CanCrashWindow))]
    private async Task CrashWindowAsync(CancellationToken cancellationToken)
    {
        await _session.CrashWindowAsync(cancellationToken);
        ProcessId = null;
    }

    private Task OpenAsync(IReadOnlyCollection<object> values, CancellationToken cancellationToken)
    {
        return RunAsync(_session.OpenWindowAsync(values, cancellationToken));
    }

    private async Task RunAsync(Task<bool> command)
    {
        FailureMessage = null;

        try
        {
            var isOpen = await command;
            ProcessId = isOpen ? _session.ProcessId : null;
            FailureMessage ??= isOpen ? null : "The window process didn't start. The console contains the cause.";
        }
        catch (OperationCanceledException)
        {
            // Revit started again before the window process connected
        }
    }

    private void OnSessionRestarted(object? sender, EventArgs eventArgs)
    {
        ProcessId = null;
        FailureMessage = null;
    }

    private void OnSessionFailed(object? sender, DesktopFailedEventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => FailureMessage = $"Revit shows a message about the failure: {eventArgs.Exception.Message}", state: null);
    }
}
