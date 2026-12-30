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

using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Backend.Desktop;
using RevitLookup.Contracts.Desktop;
using RevitLookup.Contracts.Selection;
using RevitLookup.Playground.Revit.Desktop;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Represents the installed RevitLookup, its commands on the ribbon, and the window process that they start.
/// </summary>
internal sealed partial class RevitLookupViewModel : ObservableObject, IDisposable
{
    private readonly DesktopSession _session;
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitLookupViewModel" /> class.
    /// </summary>
    /// <param name="session">The emulated add-in with its window process.</param>
    public RevitLookupViewModel(DesktopSession session)
    {
        _session = session;
        SelectedPick = Picks[0];

        session.Restarted += OnSessionRestarted;
        session.Failed += OnSessionFailed;
        session.WindowDisconnected += OnSessionWindowDisconnected;
    }

    /// <summary>
    ///     Gets the name of RevitLookup with the version that Revit loaded.
    /// </summary>
    public string Title => $"RevitLookup {_session.Updates.LoadedVersion}";

    /// <summary>
    ///     Gets the commands that open a picked object.
    /// </summary>
    public IReadOnlyList<PickOption> Picks { get; } =
    [
        new(PickKind.Face) { ObjectName = "Face", Icon = Symbol.Square, Description = "Select a face in the view to see its properties and methods" },
        new(PickKind.Edge) { ObjectName = "Edge", Icon = Symbol.Line, Description = "Select an edge in the view to see its properties and methods" },
        new(PickKind.Point) { ObjectName = "Point", Icon = Symbol.Location, Description = "Select a point on an element to see its coordinates" },
        new(PickKind.SubElement) { ObjectName = "Subelement", Icon = Symbol.SquaresNested, Description = "Select a subelement in the view to see its properties and methods" },
        new(PickKind.LinkedElement) { ObjectName = "Linked Element", Icon = Symbol.Link, Description = "Select a linked element to see its properties and methods" }
    ];

    /// <summary>
    ///     Gets or sets the command that <see cref="PickCommand" /> runs.
    /// </summary>
    [ObservableProperty]
    public partial PickOption SelectedPick { get; set; }

    /// <summary>
    ///     Gets the identifier of the window process, or <see langword="null" /> if it doesn't run.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRunning), nameof(StateText), nameof(ProcessText))]
    [NotifyCanExecuteChangedFor(nameof(CrashWindowCommand))]
    public partial int? ProcessId { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the window process runs.
    /// </summary>
    public bool IsRunning => ProcessId is not null;

    /// <summary>
    ///     Gets the text about the state of the window process.
    /// </summary>
    public string StateText => IsRunning ? "Running" : "Not running";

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
    ///     Gets the text with the identifier of the window process.
    /// </summary>
    public string ProcessText => ProcessId?.ToString(CultureInfo.InvariantCulture) ?? StateText;

    /// <inheritdoc />
    public void Dispose()
    {
        _session.Restarted -= OnSessionRestarted;
        _session.Failed -= OnSessionFailed;
        _session.WindowDisconnected -= OnSessionWindowDisconnected;
    }

    [RelayCommand]
    private Task OpenWindowAsync()
    {
        return RunAsync(static window => window.OpenAsync());
    }

    [RelayCommand]
    private Task OpenSelectionAsync()
    {
        return RunAsync(static window => window.OpenSelectionAsync());
    }

    [RelayCommand]
    private Task OpenActiveViewAsync()
    {
        return RunAsync(static window => window.OpenActiveViewAsync());
    }

    [RelayCommand]
    private Task OpenDocumentAsync()
    {
        return RunAsync(static window => window.OpenDocumentAsync());
    }

    [RelayCommand]
    private Task OpenSampleAsync()
    {
        return RunAsync(window => window.OpenAsync([_session.Addin.EntryPoints.GetFirstSample()]));
    }

    [RelayCommand]
    private async Task PickAsync()
    {
        var selection = _session.Addin.Selection;
        selection.PickChanged += OnPickChanged;

        try
        {
            await RunAsync(window => window.PickAsync(SelectedPick.Kind), "The project has no such object, or RevitLookup didn't start. The console shows the cause of an error.");
        }
        finally
        {
            selection.PickChanged -= OnPickChanged;
        }

        // The command picks the object without a click in the view
        void OnPickChanged(object? sender, EventArgs eventArgs)
        {
            selection.CompletePick(isCanceled: false);
        }
    }

    [RelayCommand(CanExecute = nameof(IsRunning))]
    private async Task CrashWindowAsync(CancellationToken cancellationToken)
    {
        await _session.CrashWindowAsync(cancellationToken);
        RefreshProcess();
    }

    private async Task RunAsync(Func<WindowOpener<Document>, Task> openAsync, string failureMessage = "RevitLookup didn't start. The console shows the cause.")
    {
        FailureMessage = null;
        var addin = _session.Addin;
        await addin.Revit.Run(() => openAsync.Invoke(addin.Window));

        // Revit can start again before the window process connects
        if (_session.Addin == addin)
        {
            RefreshProcess();
            FailureMessage ??= ProcessId is null ? failureMessage : null;
        }
    }

    private void RefreshProcess()
    {
        ProcessId = _session.IsWindowOpen ? _session.ProcessId : null;
    }

    private void OnSessionRestarted(object? sender, EventArgs eventArgs)
    {
        RefreshProcess();
        FailureMessage = null;
        OnPropertyChanged(nameof(Title));
    }

    private void OnSessionFailed(object? sender, DesktopFailedEventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => FailureMessage = eventArgs.Exception.Message, state: null);
    }

    private void OnSessionWindowDisconnected(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => RefreshProcess(), state: null);
    }
}
