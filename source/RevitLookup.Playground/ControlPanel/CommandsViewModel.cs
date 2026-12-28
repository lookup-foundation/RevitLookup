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
using RevitLookup.Contracts.Desktop;
using RevitLookup.Playground.Desktop;
using RevitLookup.Playground.Model;

namespace RevitLookup.Playground.ControlPanel;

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

        session.Restarted += OnSessionRestarted;
        session.Failed += OnSessionFailed;
    }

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
    ///     Gets the text about the window process.
    /// </summary>
    public string ProcessText => ProcessId is { } processId ? $"Ends the process {processId}. The next command starts the window again." : "Select a command to start the window.";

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
        return _session.Addin.Selection.SelectedElements is { Count: > 0 } selectedElements ? OpenAsync(selectedElements, cancellationToken) : OpenActiveViewAsync(cancellationToken);
    }

    [RelayCommand]
    private Task OpenActiveViewAsync(CancellationToken cancellationToken)
    {
        return OpenAsync(_session.Addin.Revit.Session.Document is { } document ? [document.ActiveView] : [], cancellationToken);
    }

    [RelayCommand]
    private Task OpenDocumentAsync(CancellationToken cancellationToken)
    {
        return OpenAsync(_session.Addin.Revit.Session.Document is { } document ? [document] : [], cancellationToken);
    }

    [RelayCommand(CanExecute = nameof(CanCrashWindow))]
    private async Task CrashWindowAsync(CancellationToken cancellationToken)
    {
        await _session.CrashWindowAsync(cancellationToken);
        ProcessId = null;
    }

    private async Task OpenAsync(IReadOnlyCollection<SampleObject> items, CancellationToken cancellationToken)
    {
        FailureMessage = null;

        try
        {
            var isOpen = await _session.OpenWindowAsync(items, cancellationToken);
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
