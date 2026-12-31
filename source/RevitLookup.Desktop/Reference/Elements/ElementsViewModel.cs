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

using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Search;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Windows;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Reference.Elements;

/// <summary>
///     Represents the elements that have a parameter or belong to a category.
/// </summary>
/// <remarks>The elements belong to the document of the window, or to the active document if the window has none.</remarks>
internal sealed partial class ElementsViewModel : ObservableObject, IDisposable
{
    private readonly Dictionary<IdentifierRow, int> _counts = [];
    private readonly WindowDocument _document;
    private readonly ILogger<ElementsViewModel> _logger;
    private readonly OpenObjects _openObjects;
    private readonly RevitRequests _requests;
    private readonly ISearch _search;
    private readonly RevitSession _session;
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();
    private readonly TimeProvider _timeProvider;
    private IReadOnlyList<string> _documentIds;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ElementsViewModel" /> class.
    /// </summary>
    /// <param name="search">The contract that finds the elements.</param>
    /// <param name="document">The document of the window.</param>
    /// <param name="session">The session with the changes of the model.</param>
    /// <param name="requests">The requests of this view model.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="timeProvider">The clock of the delay.</param>
    /// <param name="logger">The logger of the failures.</param>
    public ElementsViewModel(ISearch search, WindowDocument document, RevitSession session, RevitRequests requests, OpenObjects openObjects, TimeProvider timeProvider, ILogger<ElementsViewModel> logger)
    {
        _search = search;
        _document = document;
        _session = session;
        _requests = requests;
        _openObjects = openObjects;
        _timeProvider = timeProvider;
        _logger = logger;
        _documentIds = GetDocumentIds();

        document.PropertyChanged += OnDocumentPropertyChanged;
        session.ModelChanged += OnSessionModelChanged;
        session.StateChanged += OnSessionStateChanged;
    }

    /// <summary>
    ///     An event that is raised when a document opens or closes and when the window receives another document, because the known numbers are out of date.
    /// </summary>
    public event EventHandler? DocumentsChanged;

    /// <summary>
    ///     An event that is raised when Revit returned the elements that a person wants to see.
    /// </summary>
    /// <remarks>The argument contains the identifiers of the objects. The recipient is their first owner.</remarks>
    public event EventHandler<IReadOnlyList<string>>? Found;

    /// <summary>
    ///     An event that is raised when <see cref="IsWaiting" /> changes.
    /// </summary>
    public event EventHandler? IsWaitingChanged
    {
        add => _requests.IsWaitingChanged += value;
        remove => _requests.IsWaitingChanged -= value;
    }

    /// <summary>
    ///     Gets the parameter or the category, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    public partial IdentifierRow? Identifier { get; private set; }

    /// <summary>
    ///     Gets the number of the elements, or <see langword="null" /> if it's unknown.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasElements), nameof(CountText), nameof(IsVisible))]
    public partial int? Count { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether Revit counts the elements.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible))]
    public partial bool IsCounting { get; private set; }

    /// <summary>
    ///     Gets the message of the last failed request, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible))]
    public partial string? ErrorMessage { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the document contains such elements.
    /// </summary>
    public bool HasElements => Count > 0;

    /// <summary>
    ///     Gets a value indicating whether the window shows the command, its place, or the reason of a failure.
    /// </summary>
    public bool IsVisible => HasElements || IsCounting || ErrorMessage is not null;

    /// <summary>
    ///     Gets the name of the command with the number of the elements.
    /// </summary>
    public string CountText => string.Create(CultureInfo.InvariantCulture, $"Show {Count:N0} {(Count == 1 ? "Element" : "Elements")} in the Model");

    /// <summary>
    ///     Gets a value indicating whether a request waits for the end of a dialog or a command in Revit.
    /// </summary>
    public bool IsWaiting => _requests.IsWaiting;

    /// <summary>
    ///     Shows the number of the elements of another identifier if it's known.
    /// </summary>
    /// <param name="identifier">The identifier. Only a parameter and a category have elements.</param>
    public void Show(IdentifierRow? identifier)
    {
        StopCounting();
        ShowCommand.Cancel();

        ErrorMessage = null;
        Identifier = identifier is { IsParameter: true } or { IsCategory: true } ? identifier : null;
        Count = Identifier is not null && _counts.TryGetValue(Identifier, out var count) ? count : null;
    }

    /// <summary>
    ///     Reads the number of the elements if it's unknown.
    /// </summary>
    public void StartCounting()
    {
        if (Identifier is not null && Count is null && !IsCounting && _session.State.Documents.Count > 0)
        {
            CountElementsCommand.Execute(Identifier);
        }
    }

    /// <summary>
    ///     Cancels the reading of the number, because Revit processes the requests one after another.
    /// </summary>
    public void StopCounting()
    {
        CountElementsCommand.Cancel();
        IsCounting = false;
    }

    /// <summary>
    ///     Reads the number of the elements again.
    /// </summary>
    public void Refresh()
    {
        _counts.Clear();
        Show(Identifier);
        StartCounting();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _document.PropertyChanged -= OnDocumentPropertyChanged;
        _session.ModelChanged -= OnSessionModelChanged;
        _session.StateChanged -= OnSessionStateChanged;
        Show(null);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task CountElementsAsync(IdentifierRow identifier, CancellationToken cancellationToken)
    {
        IsCounting = true;

        try
        {
            await Task.Delay(DetailsViewModel.RequestDelay, _timeProvider, cancellationToken);
            var result = await _requests.SendAsync(token => _search.FindAsync(CreateRequest(identifier, take: 0), token), cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
            {
                _counts[identifier] = result.TotalCount;
                Count = result.TotalCount;
            }
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is ConnectionLostException or IOException or ObjectDisposedException)
        {
            // The window closes together with the connection
        }
        catch (RemoteRpcException exception)
        {
            LogRequestFailed(_logger, exception);
        }

        if (!cancellationToken.IsCancellationRequested)
        {
            IsCounting = false;
        }
    }

    /// <summary>
    ///     Opens the elements in the section Model.
    /// </summary>
    [RelayCommand]
    private async Task ShowAsync(CancellationToken cancellationToken)
    {
        if (Identifier is not { } identifier)
        {
            return;
        }

        ErrorMessage = null;

        try
        {
            var result = await _requests.SendAsync(token => _search.FindAsync(CreateRequest(identifier, take: int.MaxValue), token), cancellationToken);
            string[] objectIds = [..result.Objects.Select(static element => element.ObjectId)];

            if (cancellationToken.IsCancellationRequested)
            {
                // A response can arrive after the cancellation, and its objects have no owner then
                _openObjects.Add(objectIds);
                _openObjects.Release(objectIds);
                return;
            }

            _counts[identifier] = result.TotalCount;
            Count = result.TotalCount;

            if (objectIds.Length > 0)
            {
                Found?.Invoke(this, objectIds);
            }
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is ConnectionLostException or IOException or ObjectDisposedException)
        {
            // The window closes together with the connection
        }
        catch (RemoteRpcException exception)
        {
            LogRequestFailed(_logger, exception);
            ErrorMessage = IdentifierFailure.Create(identifier, exception).Reason;
        }
    }

    private FindElementsRequest CreateRequest(IdentifierRow identifier, int take)
    {
        return new FindElementsRequest
        {
            DocumentId = _document.Id,
            Category = identifier.IsCategory ? identifier.Name : null,
            Parameter = identifier.IsParameter ? identifier.Name : null,
            Conditions = [],
            Skip = 0,
            Take = take
        };
    }

    // The visible number remains until a person refreshes the section or selects another identifier
    private IReadOnlyList<string> GetDocumentIds()
    {
        return [.._session.State.Documents.Select(static document => document.Id)];
    }

    private void UpdateDocuments()
    {
        var documentIds = GetDocumentIds();
        if (documentIds.SequenceEqual(_documentIds))
        {
            return;
        }

        _documentIds = documentIds;
        ForgetCounts();
    }

    private void ForgetCounts()
    {
        _counts.Clear();
        StopCounting();
        Count = null;
        DocumentsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnDocumentPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        ForgetCounts();
    }

    private void OnSessionModelChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => _counts.Clear(), null);
    }

    private void OnSessionStateChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => UpdateDocuments(), null);
    }

    [LoggerMessage(LogLevel.Warning, "The search for the elements of an identifier failed")]
    private static partial void LogRequestFailed(ILogger logger, Exception exception);
}
