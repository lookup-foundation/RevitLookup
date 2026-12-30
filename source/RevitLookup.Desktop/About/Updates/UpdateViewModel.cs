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
using Humanizer;
using RevitLookup.Contracts.Updates;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.About.Updates;

/// <summary>
///     Represents the state of the update with its next step.
/// </summary>
/// <remarks>
///     A search and a download become visible after <see cref="InspectorViewModel.ReplacementDelay" />, and a visible one ends not earlier than after the same time.
///     The previous state is visible until then.
/// </remarks>
internal sealed partial class UpdateViewModel : ObservableObject, IDisposable
{
    private readonly UpdateMonitor _monitor;
    private readonly RevitSession _session;
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();
    private readonly TimeProvider _timeProvider;
    private readonly ITimer _timer;
    private string? _descriptionBeforeCheck;
    private UpdateStage _nextStage;
    private long _nextStageStart;
    private long _visibleStageStart;

    /// <summary>
    ///     Initializes a new instance of the <see cref="UpdateViewModel" /> class.
    /// </summary>
    /// <param name="monitor">The update of RevitLookup.</param>
    /// <param name="session">The session with the versions of Revit and RevitLookup.</param>
    /// <param name="timeProvider">The clock of the delays.</param>
    public UpdateViewModel(UpdateMonitor monitor, RevitSession session, TimeProvider timeProvider)
    {
        _monitor = monitor;
        _session = session;
        _timeProvider = timeProvider;
        _timer = timeProvider.CreateTimer(_ => PostState(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

        State = monitor.State;
        _nextStage = State.Stage;
        _nextStageStart = _visibleStageStart = timeProvider.GetTimestamp();
        monitor.StateChanged += OnMonitorStateChanged;
    }

    /// <summary>
    ///     Gets the visible state.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(Description), nameof(IsChecking), nameof(IsInProgress), nameof(IsIndeterminate), nameof(Progress), nameof(ActionText), nameof(IsOffer), nameof(LinkText), nameof(Link))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    public partial UpdateState State { get; private set; }

    /// <summary>
    ///     Gets the state in one sentence.
    /// </summary>
    public string Title => State switch
    {
        { Stage: UpdateStage.Checking } => "Checking for updates",
        _ when IsInstalledForNextStart => $"{Subject} is installed",
        { Stage: UpdateStage.Latest } => "This is the latest version",
        { Stage: UpdateStage.Available } => $"{Subject} is available",
        { Stage: UpdateStage.Downloading } => $"Downloading {Subject.ToLowerInvariant()}",
        { Stage: UpdateStage.Ready } => $"{Subject} is ready to install",
        { Stage: UpdateStage.Waiting } => $"{Subject} installs when Revit closes",
        { Stage: UpdateStage.Installing } => $"Installing {Subject.ToLowerInvariant()}",
        { Failure.Step: UpdateStep.Download } => $"Failed to download {Subject.ToLowerInvariant()}",
        { Failure.Step: UpdateStep.Installation } => $"Failed to install {Subject.ToLowerInvariant()}",
        _ => "Failed to check for updates"
    };

    /// <summary>
    ///     Gets the progress, the cause of the failure, or the next step, and the time of the last successful search.
    /// </summary>
    /// <remarks>During a search, the text is the one of the previous state. The view hides it and shows the progress in its place.</remarks>
    public string? Description => State switch
    {
        { Stage: UpdateStage.Checking } => _descriptionBeforeCheck,
        _ when IsInstalledForNextStart => "Restart Revit to use it",
        { Stage: UpdateStage.Downloading, DownloadedBytes: { } downloadedBytes, Release.SizeBytes: { } sizeBytes } => $"{FormatSize(downloadedBytes)} of {FormatSize(sizeBytes)}",
        { Stage: UpdateStage.Ready } => AppendLastCheck($"The installation starts after the last Revit {_session.RevitVersion} closes"),
        { Stage: UpdateStage.Waiting } => AppendLastCheck($"Close each open Revit {_session.RevitVersion} to start the installation"),
        { Stage: UpdateStage.Installing } => "Restart Revit after the installation",
        { Failure: { } failure } => AppendLastCheck(DescribeFailure(failure)),
        { CheckedAt: not null } => $"Last check: {LastCheck}",
        _ => null
    };

    /// <summary>
    ///     Gets the time of the last successful search, or <see langword="null" /> before the first one.
    /// </summary>
    public string? LastCheck => State.CheckedAt is { } checkedAt ? FormatTime(checkedAt) : null;

    /// <summary>
    ///     Gets a value indicating whether a search for a later version runs.
    /// </summary>
    public bool IsChecking => State.Stage is UpdateStage.Checking;

    /// <summary>
    ///     Gets a value indicating whether a download or an installation runs.
    /// </summary>
    public bool IsInProgress => State.Stage is UpdateStage.Downloading or UpdateStage.Installing;

    /// <summary>
    ///     Gets a value indicating whether the length of the operation is unknown.
    /// </summary>
    public bool IsIndeterminate => State.Stage is not UpdateStage.Downloading;

    /// <summary>
    ///     Gets the downloaded part of the installer from 0 to 1.
    /// </summary>
    public double Progress => State is { DownloadedBytes: { } downloadedBytes, Release.SizeBytes: > 0 and var sizeBytes } ? (double)downloadedBytes / sizeBytes : 0;

    /// <summary>
    ///     Gets a value indicating whether the first published release is later than the running version.
    /// </summary>
    public bool HasLaterRelease => Version.TryParse(State.Release?.Version, out var latestVersion) && Version.TryParse(_session.ProductVersion.Split('-', '+')[0], out var runningVersion) && latestVersion > runningVersion;

    /// <summary>
    ///     Gets the name of the command that <see cref="RunCommand" /> runs, or <see langword="null" /> if the state has no command.
    /// </summary>
    public string? ActionText => State switch
    {
        { Stage: UpdateStage.Checking or UpdateStage.Latest } => "Check for Updates",
        { Stage: UpdateStage.Available, Release.DownloadUrl: not null } => "Download",
        { Stage: UpdateStage.Downloading or UpdateStage.Waiting } => "Cancel",
        { Stage: UpdateStage.Ready } => "Install",
        { Failure.CanRetry: true } => "Try Again",
        _ => null
    };

    /// <summary>
    ///     Gets a value indicating whether the command downloads or installs a later version.
    /// </summary>
    public bool IsOffer => State.Stage is UpdateStage.Available or UpdateStage.Ready;

    /// <summary>
    ///     Gets the name of the page in the browser that replaces the command, or <see langword="null" /> if the state has no page.
    /// </summary>
    public string? LinkText => State switch
    {
        { Stage: UpdateStage.Available, Release.DownloadUrl: null } => "Open Release Page",
        { Failure.CanRetry: false } => "Download in Browser",
        _ => null
    };

    /// <summary>
    ///     Gets the address of the release page or of the installer.
    /// </summary>
    public Uri? Link => LinkText is not null && State.Release is { } release ? new Uri(release.DownloadUrl ?? release.PageUrl) : null;

    /// <summary>
    ///     Gets a value indicating whether the latest version replaced the files of the running one.
    /// </summary>
    private bool IsInstalledForNextStart => State.Stage is UpdateStage.Latest && HasLaterRelease;

    private bool CanRun => !IsChecking;

    private string Subject => State.Release is { } release ? $"Version {release.Version}" : "The update";

    /// <inheritdoc />
    public void Dispose()
    {
        _monitor.StateChanged -= OnMonitorStateChanged;
        _timer.Dispose();
    }

    [RelayCommand(CanExecute = nameof(CanRun))]
    private Task RunAsync(CancellationToken cancellationToken)
    {
        return State switch
        {
            { Stage: UpdateStage.Downloading or UpdateStage.Waiting } => _monitor.CancelAsync(cancellationToken),
            { Stage: UpdateStage.Available } or { Failure.Step: UpdateStep.Download } => _monitor.DownloadAsync(cancellationToken),
            { Stage: UpdateStage.Ready } or { Failure.Step: UpdateStep.Installation } => _monitor.InstallAsync(cancellationToken),
            _ => _monitor.CheckAsync(cancellationToken)
        };
    }

    // The releases of a failed search are those of the last successful one
    private string AppendLastCheck(string description)
    {
        return LastCheck is null ? description : $"{description}{Environment.NewLine}Last check: {LastCheck}";
    }

    private string FormatTime(DateTimeOffset time)
    {
        var localTime = TimeZoneInfo.ConvertTime(time, _timeProvider.LocalTimeZone);
        var date = (_timeProvider.GetLocalNow().Date - localTime.Date).Days switch
        {
            0 => "today",
            1 => "yesterday",
            _ => DateText.Format(localTime)
        };

        return string.Create(CultureInfo.InvariantCulture, $"{date}, {localTime:HH:mm}");
    }

    private static string FormatSize(long size)
    {
        return size.Bytes().ToString("0.0 MB", CultureInfo.InvariantCulture);
    }

    private static string DescribeFailure(UpdateFailure failure)
    {
        return failure switch
        {
            { CanRetry: false } => "The installation failed three times. Download the file and install it yourself.",
            { Cause: UpdateFailureCause.Connection } => "The connection to GitHub failed. Check your network and try again.",
            { Cause: UpdateFailureCause.Server, Code: { } code } => string.Create(CultureInfo.InvariantCulture, $"GitHub returned error {code}. Try again later."),
            { Cause: UpdateFailureCause.Server } => "GitHub returned an unexpected response. Try again later.",
            { Cause: UpdateFailureCause.RequestLimit } => "GitHub received too many requests from your network. Try again in an hour.",
            { Cause: UpdateFailureCause.Storage } => "Saving the file failed. Free up disk space and try again.",
            { Cause: UpdateFailureCause.DamagedFile } => "The file is damaged. Download it again.",
            { Cause: UpdateFailureCause.Signature } => "Another publisher signed the file. Download it again.",
            { Cause: UpdateFailureCause.AdministratorRights } => "The installation requires administrator rights. Try again and confirm them.",
            { Cause: UpdateFailureCause.Installer, Code: { } code } => string.Create(CultureInfo.InvariantCulture, $"Windows Installer returned error {code}. Try again."),
            { Cause: UpdateFailureCause.Installer } => "The installer stopped early. Try again.",
            _ => "Restart Revit and try again."
        };
    }

    private void OnMonitorStateChanged(object? sender, EventArgs eventArgs)
    {
        PostState();
    }

    private void PostState()
    {
        _synchronizationContext.Post(_ => ShowState(), null);
    }

    private void ShowState()
    {
        var state = _monitor.State;

        if (state.Stage != _nextStage)
        {
            _nextStage = state.Stage;
            _nextStageStart = _timeProvider.GetTimestamp();
        }

        if (state.Stage != State.Stage)
        {
            if (GetRemainingDelay(state.Stage) is var delay && delay > TimeSpan.Zero)
            {
                _timer.Change(delay, Timeout.InfiniteTimeSpan);

                return;
            }

            _visibleStageStart = _timeProvider.GetTimestamp();
            _descriptionBeforeCheck = Description;
        }

        State = state;
    }

    private TimeSpan GetRemainingDelay(UpdateStage stage)
    {
        if (stage is UpdateStage.Checking or UpdateStage.Downloading)
        {
            return InspectorViewModel.ReplacementDelay - _timeProvider.GetElapsedTime(_nextStageStart);
        }

        return State.Stage is UpdateStage.Checking or UpdateStage.Downloading ? InspectorViewModel.ReplacementDelay - _timeProvider.GetElapsedTime(_visibleStageStart) : TimeSpan.Zero;
    }
}
