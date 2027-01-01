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

using Autodesk.Revit.DB;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Backend.Sessions;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.CommandLine;
using RevitLookup.Desktop.Sections.About.Updates;
using RevitLookup.Desktop.Sections.Settings.Mcp.Clients;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Testing.Requests;
using RevitLookup.Desktop.Windows;
using RevitLookup.Desktop.Windows.Placement;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Editing;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.Testing.Timing;

namespace RevitLookup.Desktop.Testing.Windows;

/// <summary>
///     Represents the window process with an emulated Revit in the process of the test.
/// </summary>
internal sealed class ConnectedDesktop : IDisposable
{
    private readonly IHost _host;
    private readonly IDisposable _firstWindowHandler;
    private readonly IDisposable _openHandler;
    private readonly IDisposable _requestHandler;
    private readonly string _path = Path.Combine(Path.GetTempPath(), "RevitLookup.Desktop.Tests", Guid.NewGuid().ToString("N"));
    private readonly WindowSession<Document> _session;
    private readonly TimeProvider _timeProvider;
    private readonly List<LookupWindow> _windows = [];

    private Action? _objectsAction;
    private bool _hasFirstWindow;

    private ConnectedDesktop(EmulatedAddin addin, TimeProvider timeProvider, ProductFolderOptions? folders, bool isDirect)
    {
        Folders = folders ?? new ProductFolderOptions { RoamingDataPath = Path.Combine(_path, "Roaming"), LocalDataPath = Path.Combine(_path, "Local") };
        ClientFolders = AiClientFolders.Create(Path.Combine(_path, "Profile"), Path.Combine(_path, "Roaming"), Path.Combine(_path, "Local"));
        Addin = addin;
        _timeProvider = timeProvider;

        Contracts = Addin.CreateWindowContracts();
        _session = (WindowSession<Document>)Contracts.Session;
        Contracts.Session.WindowRequested += (_, _) => Interlocked.Exchange(ref _objectsAction, null)?.Invoke();
        Contracts.Selection!.Changed += (_, _) => Interlocked.Exchange(ref _objectsAction, null)?.Invoke();
        var builder = Host.CreateBuilder(pipeName: string.Empty, Environments.Production);
        builder.Services.Replace(ServiceDescriptor.Singleton<Func<CancellationToken, Task<Stream>>>(_ => Task.FromResult<Stream>(Requests = new RequestRecorder(Addin.Connect(Contracts)))));
        builder.Services.AddSingleton(Microsoft.Extensions.Options.Options.Create(Folders));
        builder.Services.Replace(ServiceDescriptor.Singleton<IRevitMainWindow>(RevitMainWindow));
        builder.Services.Replace(ServiceDescriptor.Singleton(timeProvider));
        builder.Services.Replace(ServiceDescriptor.Singleton(ClientFolders));
        builder.Services.Replace(ServiceDescriptor.Singleton(new LauncherFolders([LauncherPath])));
        builder.Services.Replace(ServiceDescriptor.Singleton(new TerminalFolders(() => [TerminalPath])));

        // The product starts the host in a job with the default priority, and a test runs with a higher one
        builder.Services.Replace(ServiceDescriptor.Singleton<SynchronizationContext>(new AvaloniaSynchronizationContext(DispatcherPriority.Default)));

        DirectRequests.Current = isDirect ? new DirectRequests(Addin, timeProvider) : null;
        if (DirectRequests.Current is { } requests)
        {
            builder.Services.Replace(ServiceDescriptor.Singleton<IInspection>(new DirectInspection(Contracts.Inspection!, requests)));
            builder.Services.Replace(ServiceDescriptor.Singleton<ITree>(new DirectTree(Contracts.Tree!, requests)));
        }

        _host = builder.Build();
        _firstWindowHandler = StyledElement.DataContextProperty.Changed.AddClassHandler<LookupWindow>((_, _) => _hasFirstWindow = true);
        _openHandler = Window.WindowOpenedEvent.AddClassHandler<LookupWindow>((window, _) => AddWindow(window));
        _requestHandler = WindowBase.TopmostProperty.Changed.AddClassHandler<LookupWindow>((window, _) => CompletedRequestCount += window.Topmost ? 0 : 1);
    }

    /// <summary>
    ///     Gets the emulated add-in.
    /// </summary>
    public EmulatedAddin Addin { get; }

    /// <summary>
    ///     Gets or sets the contracts of the add-in. A test replaces them before the connection.
    /// </summary>
    public AddinContracts Contracts { get; set; }

    /// <summary>
    ///     Gets the folders with the settings and the logs of the test.
    /// </summary>
    public ProductFolderOptions Folders { get; }

    /// <summary>
    ///     Gets the folders with the settings of the AI clients of the test.
    /// </summary>
    public AiClientFolders ClientFolders { get; }

    /// <summary>
    ///     Gets the folder with the launcher of the test.
    /// </summary>
    public string LauncherPath => Path.Combine(_path, "Launcher");

    /// <summary>
    ///     Gets the folder in which a new terminal of the test finds programs.
    /// </summary>
    public string TerminalPath => Path.Combine(_path, "Terminal");

    /// <summary>
    ///     Gets the fake main window of Revit.
    /// </summary>
    public FakeRevitMainWindow RevitMainWindow { get; } = new();

    /// <summary>
    ///     Gets the requests to the add-in, or <see langword="null" /> before the connection.
    /// </summary>
    public RequestRecorder? Requests { get; private set; }

    /// <summary>
    ///     Gets the windows in the order in which they opened for the first time.
    /// </summary>
    public IReadOnlyList<LookupWindow> Windows => _windows;

    /// <summary>
    ///     Gets the number of the requests after which the window process brought a window to the front.
    /// </summary>
    public int CompletedRequestCount { get; private set; }

    /// <summary>
    ///     Connects the window process to a new add-in and prepares its hidden window.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <param name="prepare">The changes before the start, or <see langword="null" />.</param>
    /// <param name="modelSize">The size of the emulated model.</param>
    /// <param name="timeProvider">The clock of both processes, or <see langword="null" /> for the clock of the system.</param>
    /// <param name="addin">The add-in, or <see langword="null" /> for a new one with the specified version and model.</param>
    /// <param name="folders">The folders that the caller deletes, or <see langword="null" /> for separate ones.</param>
    /// <param name="isDirect"><see langword="true" /> to read the objects and the tree through <see cref="DirectInspection" /> and <see cref="DirectTree" />; <see langword="false" /> to read them through the connection.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the window process.
    /// </returns>
    public static async Task<ConnectedDesktop> StartAsync(CancellationToken cancellationToken, int revitVersion = 2027, Action<ConnectedDesktop>? prepare = null, ModelSize modelSize = ModelSize.Medium, TimeProvider? timeProvider = null, EmulatedAddin? addin = null, ProductFolderOptions? folders = null, bool isDirect = false)
    {
        timeProvider ??= TimeProvider.System;
        var desktop = new ConnectedDesktop(addin ?? new EmulatedAddin(revitVersion, modelSize, timeProvider, NullLoggerFactory.Instance), timeProvider, folders, isDirect);
        prepare?.Invoke(desktop);

        await desktop._host.StartAsync(cancellationToken);
        await Polling.WaitUntilAsync(() => desktop._hasFirstWindow && desktop.Requests!.Count("events/subscribe") > 0 && desktop.Requests.Count("updates/getState") > 0, cancellationToken);

        return desktop;
    }

    /// <summary>
    ///     Finds a service of the window process.
    /// </summary>
    /// <typeparam name="TService">The type of the service.</typeparam>
    /// <returns>The service.</returns>
    public TService GetService<TService>() where TService : class
    {
        return _host.Services.GetRequiredService<TService>();
    }

    /// <summary>
    ///     Adds the program <c>revitlookup</c> to the folder in which a new terminal of the test finds programs.
    /// </summary>
    public void AddTerminalProgram()
    {
        Directory.CreateDirectory(TerminalPath);
        File.WriteAllText(Path.Combine(TerminalPath, TerminalFolders.GetFileName(TerminalFolders.ProgramName)), string.Empty);
    }

    /// <summary>
    ///     Runs a command of Revit that opens objects and waits until the window of the active document receives them.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="items">The objects or their sample elements.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the window of the active document.
    /// </returns>
    public async Task<LookupWindow> RequestWindowAsync(CancellationToken cancellationToken, params IReadOnlyList<object> items)
    {
        var previousObjectIds = FindActiveWindow()?.ViewModel.Explorer?.ObjectIds;

        if (items.Count > 0)
        {
            await Addin.OpenWindowAsync(items.Select(static item => item switch { SampleElement element => element.Object, SampleDocument document => document.Object, _ => item }));
        }
        else
        {
            RequestWindow(Addin.Revit.Session.ActiveDocument?.Id);
        }

        await Polling.WaitUntilAsync(() => FindActiveWindow() is { IsVisible: true } window && (items.Count == 0 || !ReferenceEquals(window.ViewModel.Explorer?.ObjectIds, previousObjectIds)), cancellationToken);
        Settle();

        return FindActiveWindow()!;
    }

    /// <summary>
    ///     Runs a command of Revit that opens the first sample.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation, which completes after the request to the window.</returns>
    public Task OpenSampleAsync()
    {
        return Addin.Revit.Run(() => Addin.Window.OpenAsync([Addin.EntryPoints.GetFirstSample()]));
    }

    /// <summary>
    ///     Requests the window of a document with its last content and waits until the window process completes the request.
    /// </summary>
    /// <param name="documentId">The identifier of the document, or <see langword="null" /> for a command without an open document.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task ShowWindowAsync(string? documentId, CancellationToken cancellationToken)
    {
        var completedCount = CompletedRequestCount;
        RequestWindow(documentId);
        await Polling.WaitUntilAsync(() => CompletedRequestCount > completedCount, cancellationToken);
        Settle();
    }

    /// <summary>
    ///     Requests the window of a document with its last content.
    /// </summary>
    /// <param name="documentId">The identifier of the document, or <see langword="null" /> for a command without an open document.</param>
    public void RequestWindow(string? documentId)
    {
        _session.RequestWindow(documentId, []);
    }

    /// <summary>
    ///     Opens windows of two documents and waits until both are visible.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the window of the first document and the window of the second one, which is active.
    /// </returns>
    public async Task<(LookupWindow First, LookupWindow Second)> OpenTwoWindowsAsync(CancellationToken cancellationToken)
    {
        var firstWindow = await RequestWindowAsync(cancellationToken);
        await ActivateDocumentAsync(await OpenDocumentAsync(cancellationToken), cancellationToken);

        return (firstWindow, await RequestWindowAsync(cancellationToken));
    }

    /// <summary>
    ///     Opens a second document and waits until the windows receive it. The active document remains active.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the document.
    /// </returns>
    public async Task<SampleDocument> OpenDocumentAsync(CancellationToken cancellationToken)
    {
        var activeDocument = Addin.Revit.Session.ActiveDocument;
        var document = Addin.Revit.OpenDocument(ModelSize.Empty);

        if (activeDocument is not null)
        {
            Addin.Revit.ActivateDocument(activeDocument);
        }

        await WaitForStateAsync(state => state.Documents.Any(openDocument => openDocument.Id == document.Id), cancellationToken);

        return document;
    }

    /// <summary>
    ///     Activates a document and waits until the windows receive the change.
    /// </summary>
    /// <param name="document">The open document.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task ActivateDocumentAsync(SampleDocument document, CancellationToken cancellationToken)
    {
        Addin.Revit.ActivateDocument(document);
        await WaitForStateAsync(state => state.Documents.Any(openDocument => openDocument.Id == document.Id && openDocument.IsActive), cancellationToken);
    }

    /// <summary>
    ///     Closes a document and waits until the windows receive the change.
    /// </summary>
    /// <param name="document">The open document.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task CloseDocumentAsync(SampleDocument document, CancellationToken cancellationToken)
    {
        Addin.Revit.CloseDocument(document);
        await WaitForStateAsync(state => state.Documents.All(openDocument => openDocument.Id != document.Id), cancellationToken);
    }

    /// <summary>
    ///     Calls an action after Revit opens the objects of the next command or selection and before the window receives their identifiers.
    /// </summary>
    /// <param name="action">The action, for example the opening of a dialog before the window reads the objects.</param>
    public void AfterNextObjects(Action action)
    {
        _objectsAction = action;
    }

    /// <summary>
    ///     Changes the time before Revit processes a request after Revit opens the objects of the next command or selection and before the window receives their identifiers.
    /// </summary>
    /// <param name="delay">The time.</param>
    public void DelayAfterNextObjects(TimeSpan delay)
    {
        AfterNextObjects(() => ChangeDelayAsync(delay, CancellationToken.None).GetAwaiter().GetResult());
    }

    /// <summary>
    ///     Changes the time before Revit processes a request, and waits for the end of the requests without a delay.
    /// </summary>
    /// <param name="delay">The time.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>A new request joins the running ones, and the changed time doesn't apply to it.</remarks>
    public async Task ChangeDelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        Addin.Revit.Settings = Addin.Revit.Settings with { Delay = delay };
        await Polling.WaitUntilAsync(() => Addin.IsWaiting(requestCount: 0), cancellationToken);
    }

    /// <summary>
    ///     Waits for a request that Revit can't start, advances the clock to the report of its wait, and waits until the window receives the reason.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>The test must start the window process with a <see cref="FakeTimeProvider" />.</remarks>
    public async Task ReportWaitAsync(CancellationToken cancellationToken)
    {
        var queue = Addin.Services.GetRequiredService<RevitQueue>();

        await Polling.WaitUntilAsync(() =>
        {
            // The window can cancel the waiting request during the advance. The time of the next request starts after it
            if (queue.WaitReason is null && Addin.IsWaiting(requestCount: 1))
            {
                ((FakeTimeProvider)_timeProvider).Advance(RevitQueue.WaitNoticeTime);
            }

            return queue.WaitReason is not null;
        }, cancellationToken);

        await Polling.WaitUntilAsync(() => GetService<RevitSession>().State.WaitReason is not null, cancellationToken);
        Settle();
    }

    /// <summary>
    ///     Changes the units of the active project and waits until the windows receive the notification about them.
    /// </summary>
    /// <param name="units">The units.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>The notification about the units follows the event of the changed document as a separate message.</remarks>
    public async Task ChangeUnitsAsync(ProjectUnits units, CancellationToken cancellationToken)
    {
        var session = GetService<RevitSession>();
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        session.UnitsChanged += OnUnitsChanged;

        try
        {
            Addin.Revit.ChangeUnits(units);
            await completion.Task.WaitAsync(cancellationToken);
            Settle();
        }
        finally
        {
            session.UnitsChanged -= OnUnitsChanged;
        }

        void OnUnitsChanged(object? sender, EventArgs eventArgs)
        {
            completion.TrySetResult();
        }
    }

    /// <summary>
    ///     Selects elements in Revit.
    /// </summary>
    /// <param name="elements">The elements of one document, or no elements to clear the selection of the active document.</param>
    /// <remarks>The delay of Revit applies to the requests of the window and not to the notification, so the window receives the notification without the clock of the test.</remarks>
    public void Select(params SampleElement[] elements)
    {
        if (Addin.Revit.Settings.Delay is { Ticks: > 0 } delay)
        {
            Addin.Revit.Settings = Addin.Revit.Settings with { Delay = TimeSpan.Zero };
            DelayAfterNextObjects(delay);
        }

        Addin.Revit.Run(() => Addin.Revit.Session.Select(elements.FirstOrDefault()?.Document ?? Addin.Revit.Session.ActiveDocument!, [..elements.Select(static element => new Reference(element.Object))]));
    }

    /// <summary>
    ///     Changes a value of an element as a command in Revit does.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <param name="value">The value.</param>
    public void Change(SampleElement element, string memberName, object value)
    {
        Addin.Revit.Run(() => new EmulatedTransactions().RunInTransaction(element.Document.Object, "Modify element attributes", () =>
        {
            element.Set(value, memberName);

            return true;
        }));
    }

    /// <summary>
    ///     Reads the log of the window process.
    /// </summary>
    /// <returns>The text, or an empty text if the log has no records.</returns>
    public string ReadLog()
    {
        var folder = new DirectoryInfo(Folders.LogPath);
        if (folder.Exists && folder.GetFiles() is [var file])
        {
            using var stream = file.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);

            return reader.ReadToEnd();
        }

        return string.Empty;
    }

    /// <summary>
    ///     Closes the connection as Revit does at its end.
    /// </summary>
    /// <remarks>The window sends no request until the connection ends.</remarks>
    public void CloseRevit()
    {
        Task.Run(CloseStreamAsync).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     Stops the service with the windows as the host does before it closes the connection.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task StopWindowsAsync(CancellationToken cancellationToken)
    {
        // If the application doesn't stop, the host reports the canceled service as a failed one
        GetService<IHostApplicationLifetime>().StopApplication();
        await GetService<WindowService>().StopAsync(cancellationToken);
    }

    /// <summary>
    ///     Runs the pending jobs, the layout, and the animations of the windows.
    /// </summary>
    public static void Settle()
    {
        for (var tick = 0; tick < 15; tick++)
        {
            Dispatcher.UIThread.RunJobs();
            DirectRequests.Current?.Receive();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        StopUpdateMonitor();
        Addin.Revit.Settings = Addin.Revit.Settings with { MemberDelay = new MemberDelay() };
        (_timeProvider as FakeTimeProvider)?.Advance(TimeSpan.FromHours(1));

        _firstWindowHandler.Dispose();
        _openHandler.Dispose();
        _requestHandler.Dispose();

        StopHost();
        _host.Dispose();
        Addin.Dispose();

        if (Directory.Exists(_path))
        {
            Directory.Delete(_path, recursive: true);
        }
    }

    private void StopUpdateMonitor()
    {
        // StreamJsonRpc forgets the failed task of a cancellation at the end of the connection. The add-in responds to this request only after its cancellation, therefore the monitor stops before the clock advances
        RunJobsUntilEnd(GetService<UpdateMonitor>().StopAsync(CancellationToken.None));
    }

    private void StopHost()
    {
        GetService<IHostApplicationLifetime>().StopApplication();
        RunJobsUntilEnd(Task.WhenAll(_host.Services.GetServices<IHostedService>().Select(static service => service.StopAsync(CancellationToken.None))));

        // StreamJsonRpc ends the pending requests during its disposal only on a thread without a synchronization context
        Task.Run(StopConnectionAsync).GetAwaiter().GetResult();
        Dispatcher.UIThread.RunJobs();
    }

    private static void RunJobsUntilEnd(Task task)
    {
        while (!task.IsCompleted)
        {
            Dispatcher.UIThread.RunJobs();
        }
    }

    private async Task CloseStreamAsync()
    {
        await SendLastRequestAsync();
        await Requests!.DisposeAsync();
        await GetService<AddinConnection>().Client.Completion;
    }

    private async Task StopConnectionAsync()
    {
        await SendLastRequestAsync().ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await _host.StopAsync();
    }

    private async Task SendLastRequestAsync()
    {
        // StreamJsonRpc forgets the failed task of a request that waits for its transmission at the end of the connection: https://github.com/microsoft/vs-streamjsonrpc/issues/1613. After the response to the last request none of them waits
        await GetService<AddinConnection>().Client.Inspection.ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = [] }, CancellationToken.None);
    }

    private async Task WaitForStateAsync(Func<SessionState, bool> condition, CancellationToken cancellationToken)
    {
        await Polling.WaitUntilAsync(() => condition.Invoke(GetService<RevitSession>().State), cancellationToken);
        Settle();
    }

    private LookupWindow? FindActiveWindow()
    {
        var documentId = Addin.Revit.Session.ActiveDocument?.Id;

        return _windows.LastOrDefault(window => !window.ViewModel.IsPinned && window.ViewModel.Document.Id == documentId);
    }

    private void AddWindow(LookupWindow window)
    {
        if (!_windows.Contains(window))
        {
            _windows.Add(window);
        }
    }
}
