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
using RevitLookup.Desktop.Sessions;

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
    private CancellationTokenSource? _loading;
    private Range _visibleRange;

    /// <summary>
    ///     Initializes a new instance of the <see cref="InspectorStep" /> class.
    /// </summary>
    /// <param name="target">The content of the step.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    protected InspectorStep(InspectorTarget target, OpenObjects openObjects)
    {
        _openObjects = openObjects;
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
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial string SearchText { get; set; } = string.Empty;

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
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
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
    public bool IsEmpty => IsLoaded && Failure is null && Rows.Count == 0;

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
    ///     Gets a value indicating whether <see cref="Cancel" /> stops a reading.
    /// </summary>
    public abstract bool CanCancel { get; }

    /// <summary>
    ///     Gets the identifier of the document with the content, or <see langword="null" /> if the content belongs to the application.
    /// </summary>
    protected virtual string? DocumentId => Target.DocumentId;

    /// <summary>
    ///     Gets a value indicating whether Revit returned the content.
    /// </summary>
    protected bool IsLoaded { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the step waits for the content.
    /// </summary>
    protected bool IsLoading => _loading is not null;

    /// <summary>
    ///     Gets the visible rows.
    /// </summary>
    protected IEnumerable<InspectorRow> VisibleRows => Rows.Take(_visibleRange);

    /// <summary>
    ///     Reads the content if the step has none and shows the list.
    /// </summary>
    public void Start()
    {
        Arrange();

        if (!IsLoaded && Failure is null)
        {
            _ = LoadAsync();
        }
    }

    /// <summary>
    ///     Cancels the reading.
    /// </summary>
    /// <remarks>The next call of <see cref="SetVisibleRange" /> continues the reading of the rows.</remarks>
    public void Stop()
    {
        _loading?.Cancel();
        _loading = null;
        StopReading();
    }

    /// <summary>
    ///     Cancels the reading by the decision of a person.
    /// </summary>
    public abstract void Cancel();

    /// <summary>
    ///     Reads the content again.
    /// </summary>
    /// <remarks>The rows show their previous values until Revit returns the current ones.</remarks>
    public void Refresh()
    {
        Stop();
        Failure = null;
        IsOutdated = false;
        MarkUnread();
        _ = LoadAsync();
        ReadVisibleRows();
    }

    /// <summary>
    ///     Marks the rows after a change of the model.
    /// </summary>
    public void MarkOutdated()
    {
        if (!IsLoaded)
        {
            return;
        }

        IsOutdated = true;
        MarkRowsOutdated();
    }

    /// <summary>
    ///     Reads the rows that became visible.
    /// </summary>
    /// <param name="range">The indexes of the rows.</param>
    public void SetVisibleRange(Range range)
    {
        _visibleRange = range;
        ReadVisibleRows();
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
        TargetOpened?.Invoke(this, new TargetOpenedEventArgs(target with { DocumentId = target.DocumentId ?? DocumentId }, isNewWindow));
    }

    /// <inheritdoc />
    public virtual void Dispose()
    {
        Stop();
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
    ///     Marks each row whose value the model can change.
    /// </summary>
    protected abstract void MarkRowsOutdated();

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
    ///     Marks the content as known.
    /// </summary>
    protected void CompleteLoading()
    {
        IsLoaded = true;
    }

    /// <summary>
    ///     Shows an error in place of the list.
    /// </summary>
    /// <param name="exception">The error of the request.</param>
    protected void Fail(Exception exception)
    {
        Stop();
        Status = string.Empty;
        Failure = InspectorFailure.Create(exception);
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

    partial void OnSearchTextChanged(string value)
    {
        Arrange();
    }

    private async Task LoadAsync()
    {
        using var loading = new CancellationTokenSource();
        _loading = loading;

        try
        {
            await LoadAsync(loading.Token);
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
            _loading = null;
        }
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
