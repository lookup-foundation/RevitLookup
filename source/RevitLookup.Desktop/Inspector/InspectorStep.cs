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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Represents a step of the breadcrumbs with its list.
/// </summary>
/// <remarks>The user interface thread calls the methods.</remarks>
internal abstract partial class InspectorStep : ObservableObject, IDisposable
{
    /// <summary>
    ///     The number of the names whose widths the list measures.
    /// </summary>
    /// <remarks>The widest name of a class of the Revit API is one of its two longest names.</remarks>
    private const int LongestNameCount = 4;

    private readonly OpenObjects _openObjects;
    private readonly IReadOnlyList<string> _retainedIds;
    private readonly TimeProvider _timeProvider;
    private bool _isComplete;
    private bool _isFailureOutdated;
    private CancellationTokenSource? _loading;
    private TaskCompletionSource? _preparation;
    private Range _visibleRange;

    /// <summary>
    ///     Initializes a new instance of the <see cref="InspectorStep" /> class.
    /// </summary>
    /// <param name="target">The content of the step.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="timeProvider">The clock that measures the delays.</param>
    protected InspectorStep(InspectorTarget target, OpenObjects openObjects, TimeProvider timeProvider)
    {
        _openObjects = openObjects;
        _timeProvider = timeProvider;
        _retainedIds = openObjects.Retain(target.ObjectIds);
        Target = target;
    }

    /// <summary>
    ///     An event that is raised when a person opens a value.
    /// </summary>
    public event EventHandler<TargetOpenedEventArgs>? TargetOpened;

    /// <summary>
    ///     An event that is raised when the list scrolls to a row.
    /// </summary>
    public event EventHandler<InspectorRow>? RowRequested;

    /// <summary>
    ///     An event that is raised when a person continues in the pane at the right of the list.
    /// </summary>
    public event EventHandler? DetailsRequested;

    /// <summary>
    ///     An event that is raised when Revit rejects a change and the step has no place for the reason.
    /// </summary>
    /// <remarks>The argument is the reason, or <see langword="null" /> after a person changes the text again.</remarks>
    public event EventHandler<string?>? ChangeRejected;

    /// <summary>
    ///     Gets the content of the step.
    /// </summary>
    [ObservableProperty]
    public partial InspectorTarget Target { get; protected set; }

    /// <summary>
    ///     Gets the rows of the list.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<InspectorRow> Rows { get; protected set; } = [];

    /// <summary>
    ///     Gets or sets the selected row.
    /// </summary>
    [ObservableProperty]
    public partial InspectorRow? SelectedRow { get; set; }

    /// <summary>
    ///     Gets or sets the text that filters the rows by their names and values.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty), nameof(CanShowAll))]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>
    ///     Gets the selected rows in the order of the list.
    /// </summary>
    /// <remarks>The list contains <see cref="SelectedRow" />.</remarks>
    public IReadOnlyList<InspectorRow> SelectedRows { get; private set; } = [];

    /// <summary>
    ///     Gets the longest names, which set the width of the first column.
    /// </summary>
    /// <remarks>The search doesn't change the names.</remarks>
    [ObservableProperty]
    public partial IReadOnlyList<string> LongestNames { get; private set; } = [];

    /// <summary>
    ///     Gets the reason why the window can't show the content, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty), nameof(CountText))]
    public partial InspectorFailure? Failure { get; private set; }

    /// <summary>
    ///     Gets the summary of the reading.
    /// </summary>
    [ObservableProperty]
    public partial string Status { get; protected set; } = string.Empty;

    /// <summary>
    ///     Gets a value indicating whether the model changed after the reading.
    /// </summary>
    [ObservableProperty]
    public partial bool IsOutdated { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the content is known and no row corresponds to the filter.
    /// </summary>
    public bool IsEmpty => HasList && Rows.Count == 0;

    /// <summary>
    ///     Gets a value indicating whether <see cref="ShowAll" /> can add rows to an empty list.
    /// </summary>
    public virtual bool CanShowAll => SearchText.Length > 0;

    /// <summary>
    ///     Gets a value indicating whether the list waits for its first rows.
    /// </summary>
    public bool IsPending => IsLoading && !IsLoaded;

    /// <summary>
    ///     Gets a value indicating whether the step has rows or the reason why it can't show them.
    /// </summary>
    public bool HasContent => IsLoaded || Failure is not null;

    /// <summary>
    ///     Gets the state of the step.
    /// </summary>
    public StepState State { get; private set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the window waited for the content before it showed the step.
    /// </summary>
    /// <remarks>The bars in place of the unread values appear at once, because their delay is over.</remarks>
    public bool IsDelayed { get; set; }

    /// <summary>
    ///     Gets or sets the vertical position of the list.
    /// </summary>
    public double ScrollOffset { get; set; }

    /// <summary>
    ///     Gets the prompt of the search.
    /// </summary>
    public abstract string SearchPrompt { get; }

    /// <summary>
    ///     Gets the text in place of the list without rows.
    /// </summary>
    public abstract string EmptyText { get; }

    /// <summary>
    ///     Gets the number of the rows without a filter, or an empty text if the list of the kinds shows it or the number is unknown.
    /// </summary>
    public abstract string CountText { get; }

    /// <summary>
    ///     Gets a value indicating whether <see cref="Cancel" /> stops a reading.
    /// </summary>
    public abstract bool CanCancel { get; }

    /// <summary>
    ///     Gets a value indicating whether the step shows quantities in the previous units until the next reading.
    /// </summary>
    public virtual bool HasOutdatedQuantities => false;

    /// <summary>
    ///     Gets the identifier of the document with the content, or <see langword="null" /> if the content belongs to the application.
    /// </summary>
    public virtual string? DocumentId => Target.DocumentId;

    /// <summary>
    ///     Gets the path that opens the content again, or <see langword="null" /> if the content has none.
    /// </summary>
    public virtual string? ContentPath => Target.Path;

    /// <summary>
    ///     Gets a value indicating whether Revit returned the content.
    /// </summary>
    protected bool IsLoaded { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the step shows its rows, because Revit returned them and no <see cref="Failure" /> replaces them.
    /// </summary>
    protected bool HasList => IsLoaded && Failure is null;

    /// <summary>
    ///     Gets a value indicating whether the step waits for the content.
    /// </summary>
    public bool IsLoading => _loading is not null;

    /// <summary>
    ///     Gets a value indicating whether the window shows the step.
    /// </summary>
    protected bool IsVisible => State is StepState.Open or StepState.Paused or StepState.Replaced;

    /// <summary>
    ///     Gets a value indicating whether a person sees the reason under the field of a rejected change.
    /// </summary>
    protected virtual bool HasVisibleReason => State is StepState.Open or StepState.Paused;

    /// <summary>
    ///     Gets the number of the rows that fit into the list.
    /// </summary>
    /// <value>Defaults to 0 until the view measures the list.</value>
    protected int FittingRowCount { get; private set; }

    /// <summary>
    ///     Gets the visible rows.
    /// </summary>
    protected IEnumerable<InspectorRow> VisibleRows => Rows.Take(_visibleRange);

    /// <summary>
    ///     Gets a value indicating whether a visible row waits for its request.
    /// </summary>
    protected abstract bool HasUnreadVisibleRows { get; }

    /// <summary>
    ///     Reads the content and the first rows before the window shows the step.
    /// </summary>
    /// <param name="rowCount">The number of the rows that fit into the list.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the waiting. The reading continues.</param>
    /// <returns>A task that represents the asynchronous reading.</returns>
    public Task PrepareAsync(int rowCount, CancellationToken cancellationToken)
    {
        State = StepState.Preparing;

        // A step that was open before opens at its last scroll position
        if (!HasContent)
        {
            _visibleRange = ..rowCount;
            FittingRowCount = rowCount;
        }

        Read();

        return WaitForPreparationAsync(cancellationToken);
    }

    /// <summary>
    ///     Reads the content that describes the hidden rows before the window shows the step.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the waiting. The reading continues.</param>
    /// <returns>A task that represents the asynchronous reading.</returns>
    /// <remarks>The rows that Revit reads slowly appear later.</remarks>
    public virtual Task PrepareHiddenRowsAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    ///     Reads the content that the step lacks and shows the list.
    /// </summary>
    public virtual void Start()
    {
        State = StepState.Open;
        Read();
    }

    /// <summary>
    ///     Cancels the reading until the next call of <see cref="Start" />.
    /// </summary>
    /// <param name="state">The state without a reading.</param>
    public void Stop(StepState state)
    {
        State = state;
        Stop();
    }

    /// <summary>
    ///     Cancels the reading by the decision of a person.
    /// </summary>
    public abstract void Cancel();

    /// <summary>
    ///     Cancels the evaluations and the openings that a person started.
    /// </summary>
    public virtual void CancelCommands()
    {
    }

    /// <summary>
    ///     Reads the content again.
    /// </summary>
    /// <remarks>
    ///     The rows show their previous values until Revit returns the current ones.
    ///     The previous <see cref="Failure" /> remains until the response, but at most during <see cref="InspectorViewModel.ReplacementDelay" />.
    /// </remarks>
    public void Refresh()
    {
        Stop();
        _isComplete = false;
        _isFailureOutdated = Failure is not null;
        IsOutdated = false;
        MarkUnread();
        _ = LoadAsync();
        ReadVisibleRows();
    }

    /// <summary>
    ///     Marks the content after a change of the model.
    /// </summary>
    public void MarkOutdated()
    {
        IsOutdated = IsLoaded;
    }

    /// <summary>
    ///     Reads the quantities again after a change of the units.
    /// </summary>
    /// <remarks>The previous quantities remain visible until the responses. A closed step reads its quantities before it opens again.</remarks>
    public virtual void ReadQuantities()
    {
    }

    /// <summary>
    ///     Shows the numbers with the digits that the settings select.
    /// </summary>
    public abstract void UpdateNumbers();

    /// <summary>
    ///     Reads the rows that became visible.
    /// </summary>
    /// <param name="range">The indexes of the rows.</param>
    public void SetVisibleRange(Range range)
    {
        _visibleRange = range;
        FittingRowCount = Math.Max(FittingRowCount, range.End.Value - range.Start.Value);

        if (State is StepState.Open)
        {
            ReadVisibleRows();
        }
    }

    /// <summary>
    ///     Removes the search and the filters.
    /// </summary>
    public virtual void ShowAll()
    {
        SearchText = string.Empty;
    }

    /// <summary>
    ///     Applies the filters to the rows.
    /// </summary>
    public abstract void Arrange();

    /// <summary>
    ///     Opens a value.
    /// </summary>
    /// <param name="target">The value.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the value in a new window; otherwise, <see langword="false" />.</param>
    public void OpenTarget(InspectorTarget target, bool isNewWindow)
    {
        OpenTargets([target], isNewWindow);
    }

    /// <summary>
    ///     Opens the objects that a command returned.
    /// </summary>
    /// <param name="action">The command.</param>
    /// <param name="objectIds">The identifiers of the objects.</param>
    public void OpenResult(ObjectAction action, IReadOnlyList<string> objectIds)
    {
        if (objectIds.Count == 0)
        {
            return;
        }

        OpenTarget(new SelectionTarget { SelectedIds = objectIds, Name = string.Create(CultureInfo.InvariantCulture, $"{action.Name} ({objectIds.Count:N0})") }, isNewWindow: false);
        _openObjects.Release(objectIds);
    }

    /// <summary>
    ///     Opens an element that a picture of the pane shows.
    /// </summary>
    /// <param name="element">The element. The step releases it after the opening.</param>
    public void OpenElement(InspectedObject element)
    {
        OpenTarget(new ObjectTarget { ObjectId = element.ObjectId, Name = element.Name, Path = element.Path }, isNewWindow: false);
        _openObjects.Release([element.ObjectId]);
    }

    /// <summary>
    ///     Selects rows.
    /// </summary>
    /// <param name="rows">The rows in the order of the list.</param>
    /// <param name="mainRow">The row that the keyboard and the details use, or <see langword="null" /> if no row is selected.</param>
    /// <remarks>If the list has other selected rows, the first of them replaces the header of a group.</remarks>
    public void Select(IReadOnlyList<InspectorRow> rows, InspectorRow? mainRow)
    {
        SelectedRows = rows;
        SelectedRow = mainRow is GroupRow ? rows.FirstOrDefault(row => row is not GroupRow, mainRow) : mainRow;
    }

    /// <summary>
    ///     Shows the pane at the right of the list.
    /// </summary>
    public void RequestDetails()
    {
        DetailsRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Selects the texts that a person can copy from the selected rows.
    /// </summary>
    /// <param name="objects">The result of <see cref="DescribeSelectionAsync" />, or an empty list if Revit hasn't returned it.</param>
    /// <returns>The texts.</returns>
    public abstract CopyOptions GetCopyOptions(IReadOnlyList<InspectedObject> objects);

    /// <summary>
    ///     Creates the text of the selected rows for the clipboard.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains one line for each row with this text, or a JSON array.
    /// </returns>
    public abstract Task<string> CreateCopyTextAsync(CopyFormat format, CancellationToken cancellationToken);

    /// <summary>
    ///     Reads the descriptions of the objects in the selected rows, on which the commands of Revit act.
    /// </summary>
    /// <param name="includesUnread"><see langword="true" /> to read each selected item of a collection; <see langword="false" /> to use the items that the list already shows.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the objects, or an empty list if the rows contain only plain values. The description of a single object contains its commands.
    /// </returns>
    public abstract Task<IReadOnlyList<InspectedObject>> DescribeSelectionAsync(bool includesUnread, CancellationToken cancellationToken);

    /// <inheritdoc />
    public virtual void Dispose()
    {
        Stop(StepState.Closed);
        _openObjects.Release(_retainedIds);
    }

    /// <summary>
    ///     Reads the content without the values of the rows.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous reading.</returns>
    protected abstract Task LoadAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Reads the visible rows before the others.
    /// </summary>
    protected abstract void ReadVisibleRows();

    /// <summary>
    ///     Cancels the reading of the rows.
    /// </summary>
    protected abstract void StopReading();

    /// <summary>
    ///     Marks the content of the rows as unread.
    /// </summary>
    protected abstract void MarkUnread();

    /// <summary>
    ///     Opens the value of an object together with the object.
    /// </summary>
    /// <param name="targets">The next steps of the breadcrumbs.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the value in a new window; otherwise, <see langword="false" />.</param>
    protected void OpenTargets(IReadOnlyList<InspectorTarget> targets, bool isNewWindow)
    {
        if (State is not StepState.Replaced)
        {
            TargetOpened?.Invoke(this, new TargetOpenedEventArgs([..targets.Select(target => target with { DocumentId = target.DocumentId ?? DocumentId })], isNewWindow));
        }
    }

    /// <summary>
    ///     Selects a row and scrolls the list to it.
    /// </summary>
    /// <param name="row">The row.</param>
    protected void ShowRow(InspectorRow row)
    {
        SelectedRow = row;
        RowRequested?.Invoke(this, row);
    }

    /// <summary>
    ///     Cancels the requests.
    /// </summary>
    protected void Stop()
    {
        _loading?.Cancel();
        SetLoading(null);
        StopReading();
    }

    /// <summary>
    ///     Cancels the requests by the decision of a person.
    /// </summary>
    /// <remarks>If the content is unknown, <see cref="Failure" /> replaces the list.</remarks>
    protected void CancelReading()
    {
        Stop();

        if (!IsLoaded)
        {
            Failure ??= InspectorFailure.Canceled;
            CompletePreparation();
        }
    }

    /// <summary>
    ///     Marks the content as known.
    /// </summary>
    protected void CompleteLoading()
    {
        IsLoaded = true;
        OnPropertyChanged(nameof(IsPending));
    }

    /// <summary>
    ///     Waits until the first rows have their content.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the waiting.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    protected Task WaitForPreparationAsync(CancellationToken cancellationToken)
    {
        var preparation = new TaskCompletionSource();
        _preparation = preparation;

        CompletePreparation();

        return preparation.Task.WaitAsync(cancellationToken);
    }

    /// <summary>
    ///     Completes <see cref="PrepareAsync" /> if the first rows have their content.
    /// </summary>
    /// <remarks>A search shows its first match or the message that the list is empty.</remarks>
    protected void CompletePreparation()
    {
        if (_preparation is not { } preparation)
        {
            return;
        }

        if (Failure is not null || _isComplete && !HasUnreadVisibleRows && (Rows.Count > 0 || !CanCancel))
        {
            _preparation = null;
            preparation.SetResult();
        }
    }

    /// <summary>
    ///     Shows an error in place of the list.
    /// </summary>
    /// <param name="exception">The error of the request.</param>
    /// <remarks>The method ignores the end of the connection, because the window closes together with it.</remarks>
    public void Fail(Exception exception)
    {
        if (exception is ConnectionLostException or ObjectDisposedException)
        {
            Stop();
            return;
        }

        Fail(InspectorFailure.Create(exception));
    }

    /// <summary>
    ///     Shows a reason in place of the list.
    /// </summary>
    /// <param name="failure">The reason.</param>
    protected void Fail(InspectorFailure failure)
    {
        Stop();
        Status = string.Empty;
        _isFailureOutdated = false;
        Failure = failure;
        CompletePreparation();
    }

    /// <summary>
    ///     Shows the progress of a reading in the status bar.
    /// </summary>
    /// <param name="readCount">The number of the objects that Revit returned.</param>
    /// <param name="objectCount">The number of all objects.</param>
    protected void ShowReadCount(int readCount, int objectCount)
    {
        Status = string.Create(CultureInfo.InvariantCulture, $"{readCount:N0} of {objectCount:N0} objects read");
    }

    /// <summary>
    ///     Creates the field that changes a value.
    /// </summary>
    /// <param name="member">The member with the current value.</param>
    /// <param name="text">The text that writes the current value again, or <see langword="null" /> if the objects have different values.</param>
    /// <param name="placeholder">The text of the empty field.</param>
    /// <param name="write">The function that writes the new text to the model.</param>
    /// <returns>The field.</returns>
    protected ValueEditor CreateEditor(InspectedMember member, string? text, string? placeholder, Func<string, CancellationToken, Task> write)
    {
        var editor = new ValueEditor(write) { Name = member.DisplayName, InitialText = text, Options = member.EditedOptions, Placeholder = placeholder };
        editor.ErrorsChanged += OnEditorErrorsChanged;
        editor.Failed += (_, exception) => Fail(exception);

        return editor;
    }

    /// <summary>
    ///     Shows rows if they differ from the visible ones.
    /// </summary>
    /// <param name="rows">The rows.</param>
    protected void Show(IReadOnlyList<InspectorRow> rows)
    {
        if (!rows.SequenceEqual(Rows, InspectorRowComparer.Instance))
        {
            Rows = rows;
        }

        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(CanShowAll));
        OnPropertyChanged(nameof(EmptyText));
    }

    /// <summary>
    ///     Adds names to the ones that set the width of the first column.
    /// </summary>
    /// <param name="names">The names of the rows.</param>
    protected void MeasureNames(IEnumerable<string> names)
    {
        var longestNames = names.Concat(LongestNames).Distinct().OrderByDescending(name => name.Length).Take(LongestNameCount).ToArray();

        if (!longestNames.SequenceEqual(LongestNames))
        {
            LongestNames = longestNames;
        }
    }

    /// <summary>
    ///     Selects the rows of the same kind as <see cref="SelectedRow" />.
    /// </summary>
    /// <typeparam name="TRow">The kind.</typeparam>
    /// <returns>The rows in the order of the list, or an empty list if the main row has another kind.</returns>
    protected IReadOnlyList<TRow> GetSelectedRows<TRow>() where TRow : InspectorRow
    {
        return SelectedRow is TRow ? SelectedRows.OfType<TRow>().ToArray() : [];
    }

    private void OnEditorErrorsChanged(object? sender, DataErrorsChangedEventArgs eventArgs)
    {
        if (!HasVisibleReason)
        {
            ChangeRejected?.Invoke(this, ((ValueEditor)sender!).Error);
        }
    }

    partial void OnSelectedRowChanged(InspectorRow? value)
    {
        if (value is null || !SelectedRows.Contains(value))
        {
            SelectedRows = value is null ? [] : [value];
        }
    }

    partial void OnRowsChanged(IReadOnlyList<InspectorRow> value)
    {
        if (SelectedRows.Count > 1)
        {
            SelectVisibleRows();
        }

        // The view reports the visible rows only after the step opens
        if (State is StepState.Preparing)
        {
            ReadVisibleRows();
        }
    }

    // The commands act only on the rows that a person sees
    private void SelectVisibleRows()
    {
        var selectedRows = SelectedRows.ToHashSet();
        var visibleRows = Rows.Where(selectedRows.Contains).ToArray();

        if (visibleRows.Length > 0)
        {
            Select(visibleRows, visibleRows.Contains(SelectedRow) ? SelectedRow : visibleRows[0]);
        }
        else
        {
            SelectedRows = SelectedRow is null ? [] : [SelectedRow];
        }
    }

    partial void OnSearchTextChanged(string value)
    {
        Arrange();
    }

    private void Read()
    {
        Arrange();

        if (!_isComplete && (Failure is null || _isFailureOutdated) && !IsLoading)
        {
            _ = LoadAsync();
        }

        if (VisibleRows.Any())
        {
            ReadVisibleRows();
        }
    }

    private async Task LoadAsync()
    {
        using var loading = new CancellationTokenSource();
        SetLoading(loading);

        if (_isFailureOutdated)
        {
            _ = RemoveOutdatedFailureAsync(loading.Token);
        }

        try
        {
            await LoadAsync(loading.Token);
            _isComplete = !loading.IsCancellationRequested;

            if (_isComplete)
            {
                RemoveOutdatedFailure();
            }
        }
        catch (OperationCanceledException) when (loading.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (!loading.IsCancellationRequested)
        {
            Fail(exception);
        }
        catch (Exception)
        {
            // The step doesn't wait for a request that failed after its cancellation
        }

        if (_loading == loading)
        {
            SetLoading(null);
            CompletePreparation();
        }
    }

    private async Task RemoveOutdatedFailureAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(InspectorViewModel.ReplacementDelay, _timeProvider, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);

        if (!cancellationToken.IsCancellationRequested)
        {
            RemoveOutdatedFailure();
        }
    }

    private void RemoveOutdatedFailure()
    {
        if (_isFailureOutdated)
        {
            _isFailureOutdated = false;
            Failure = null;
        }
    }

    private void SetLoading(CancellationTokenSource? loading)
    {
        _loading = loading;
        OnPropertyChanged(nameof(IsPending));
    }

    /// <summary>
    ///     Compares rows of two lists.
    /// </summary>
    private sealed class InspectorRowComparer : IEqualityComparer<InspectorRow>
    {
        public static readonly InspectorRowComparer Instance = new();

        /// <inheritdoc />
        public bool Equals(InspectorRow? first, InspectorRow? second)
        {
            return ReferenceEquals(first, second) || first is GroupRow firstGroup && second is GroupRow secondGroup && firstGroup.IsSame(secondGroup);
        }

        /// <inheritdoc />
        public int GetHashCode(InspectorRow row)
        {
            return row.Name.GetHashCode();
        }
    }
}
