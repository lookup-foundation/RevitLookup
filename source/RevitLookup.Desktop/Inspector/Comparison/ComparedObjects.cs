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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Comparison.Distributions;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Objects;

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Represents the rows of the objects of a set and the queue in which Revit reads them.
/// </summary>
/// <remarks>An <see cref="ObjectComparison" /> contains the values of one reading.</remarks>
internal sealed class ComparedObjects
{
    /// <summary>
    ///     The number of the objects that Revit reads without a command of a person.
    /// </summary>
    /// <remarks>
    ///     A person waits for a result with attention <see href="https://www.nngroup.com/articles/response-times-3-important-limits/">about 10 seconds</see>.
    ///     The add-in and the window require 0.4 ms for an object, therefore the calls of Revit for an object can take 1.6 ms.
    /// </remarks>
    private const int ObjectLimit = 5_000;

    private readonly ObjectReader _objectReader;
    private readonly Action<ItemRow, bool> _open;
    private readonly ComparisonReader _reader;
    private bool _isReadingAll;

    /// <summary>
    ///     The values that <see cref="Comparison" /> replaced, or <see langword="null" /> if Revit returned all current ones.
    /// </summary>
    private ObjectComparison? _previousComparison;

    /// <summary>
    ///     The objects whose values Revit reads without the scrolling of the table.
    /// </summary>
    private ItemRow[] _queue = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="ComparedObjects" /> class.
    /// </summary>
    /// <param name="objectReader">The requests to Revit.</param>
    /// <param name="timeProvider">The clock that measures the responses.</param>
    /// <param name="open">A function that opens an object. The second argument is <see langword="true" /> for a new window.</param>
    public ComparedObjects(ObjectReader objectReader, TimeProvider timeProvider, Action<ItemRow, bool> open)
    {
        _objectReader = objectReader;
        _open = open;
        _reader = new ComparisonReader(objectReader, timeProvider) { Comparison = new ObjectComparison(0) };
    }

    /// <summary>
    ///     An event that is raised when Revit returns the values of objects.
    /// </summary>
    public event EventHandler? RowsRead
    {
        add => _reader.RowsRead += value;
        remove => _reader.RowsRead -= value;
    }

    /// <summary>
    ///     An event that is raised when Revit rejects a request.
    /// </summary>
    public event EventHandler<RequestFailedEventArgs>? Failed
    {
        add => _reader.Failed += value;
        remove => _reader.Failed -= value;
    }

    /// <summary>
    ///     Gets the objects in the order of the set.
    /// </summary>
    public ItemRow[] Rows { get; private set; } = [];

    /// <summary>
    ///     Gets the values that the window shows.
    /// </summary>
    public ObjectComparison Comparison { get; private set; } = new(0);

    /// <summary>
    ///     Gets the values that Revit returned after the last call of <see cref="MarkUnread" />.
    /// </summary>
    /// <remarks><see cref="ShowNextComparison" /> replaces <see cref="Comparison" /> with them.</remarks>
    public ObjectComparison NextComparison => _reader.Comparison;

    /// <summary>
    ///     Gets or sets a value indicating whether <see cref="Comparison" /> contains quantities in the previous units.
    /// </summary>
    public bool HasOutdatedQuantities { get; set; }

    /// <summary>
    ///     Gets a value indicating whether an object of the queue has no values.
    /// </summary>
    public bool HasUnreadRows => _reader.HasUnreadRows;

    /// <summary>
    ///     Gets a value indicating whether a visible object has no values.
    /// </summary>
    public bool HasUnreadVisibleRows => _reader.HasUnreadVisibleRows;

    /// <summary>
    ///     Gets the number of the objects without values.
    /// </summary>
    public int UnreadCount => Rows.Count(static row => row.IsUnread);

    /// <summary>
    ///     Gets the number of the objects that Revit can't return.
    /// </summary>
    public int UnreadableCount => Rows.Count(static row => row.Failure is not null);

    /// <summary>
    ///     Replaces the objects.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <param name="comparison">The values that Revit already returned, or <see langword="null" />.</param>
    /// <param name="filter">The members that the next reading contains.</param>
    public void Show(IReadOnlyList<string> objectIds, ObjectComparison? comparison, MemberFilter filter)
    {
        var previousRows = Rows.Length == objectIds.Count ? Rows : [];
        Rows = objectIds.Select((objectId, index) => new ItemRow(index, objectId, index < previousRows.Length ? previousRows[index].Content : null, _open)).ToArray();
        _reader.Comparison = comparison ?? CreateComparison(filter);

        foreach (var row in Rows)
        {
            if (_reader.Comparison.GetObject(row.Index) is { } inspectedObject)
            {
                row.Show(inspectedObject, _objectReader.DecimalDigitCount);
            }
        }
    }

    /// <summary>
    ///     Finds a value of an object.
    /// </summary>
    /// <param name="row">The object.</param>
    /// <param name="member">The member.</param>
    /// <returns>The value, or <see langword="null" /> if Revit hasn't returned it.</returns>
    /// <remarks>After a refresh, an object has its previous values until Revit returns the current ones.</remarks>
    public ValueFrequency? FindValue(ItemRow row, ComparedMemberRow member)
    {
        var comparison = Comparison.IsRead(row.Index) ? Comparison : _previousComparison;

        return comparison?.Find(row.Index, member.Values.Key);
    }

    /// <summary>
    ///     Finds the reading that returned a value.
    /// </summary>
    /// <param name="member">The member with the value.</param>
    /// <param name="value">The result of <see cref="FindValue" />.</param>
    /// <returns>The values of this reading.</returns>
    public ObjectComparison FindComparison(ComparedMemberRow member, ValueFrequency value)
    {
        return Comparison.Find(member.Values.Key)!.Frequencies.Contains(value) ? Comparison : _previousComparison!;
    }

    /// <summary>
    ///     Finds the reason why Revit returned no object of the queue.
    /// </summary>
    /// <returns>The reason, or <see langword="null" /> if Revit returned an object or hasn't returned it yet.</returns>
    public InspectorFailure? FindCommonFailure()
    {
        if (_queue.Length == 0 || _queue.Any(static row => row.Failure is null))
        {
            return null;
        }

        return _queue.FirstOrDefault(static row => row.Failure != InspectorFailure.ObjectDeleted)?.Failure ?? InspectorFailure.ObjectsDeleted;
    }

    /// <summary>
    ///     Reads the objects up to the limit, or all of them after <see cref="ReadAll" />.
    /// </summary>
    public void Read()
    {
        var rows = ComparisonReader.Spread(Rows);

        SetQueue([.._isReadingAll ? rows : rows.Take(ObjectLimit)]);
    }

    /// <summary>
    ///     Reads the objects above the limit.
    /// </summary>
    public void ReadAll()
    {
        _isReadingAll = true;
        Read();
    }

    /// <summary>
    ///     Reads the values of the same objects again.
    /// </summary>
    /// <param name="filter">The members that the reading contains.</param>
    public void ReadAgain(MemberFilter filter)
    {
        _reader.Stop();
        SetQueue([.._queue.Union(Rows.Where(static row => !row.IsUnread))]);
        MarkUnread(filter);
    }

    /// <summary>
    ///     Marks the values as unread. The window shows them until Revit returns the next ones.
    /// </summary>
    /// <param name="filter">The members that the next reading contains.</param>
    public void MarkUnread(MemberFilter filter)
    {
        _reader.Comparison = CreateComparison(filter);

        foreach (var row in Rows)
        {
            row.MarkUnread();
        }
    }

    /// <summary>
    ///     Reads the visible objects before the queue.
    /// </summary>
    /// <param name="rows">The visible objects.</param>
    public void SetVisibleRows(IReadOnlyList<ItemRow> rows)
    {
        _reader.SetVisibleRows(rows);
    }

    /// <summary>
    ///     Cancels the requests. The next call of <see cref="SetVisibleRows" /> continues the reading.
    /// </summary>
    public void Stop()
    {
        _reader.Stop();
    }

    /// <summary>
    ///     Removes the objects without values from the queue.
    /// </summary>
    /// <returns><see langword="true" /> if Revit returned values of this reading; otherwise, <see langword="false" />.</returns>
    /// <remarks>If Revit returned no values, the method removes all objects from the queue.</remarks>
    public bool Cancel()
    {
        _isReadingAll = false;

        if (NextComparison.ReadCount == 0)
        {
            ClearQueue();
            return false;
        }

        SetQueue([.._queue.Where(static row => !row.IsUnread)]);

        return true;
    }

    /// <summary>
    ///     Removes all objects from the queue.
    /// </summary>
    public void ClearQueue()
    {
        SetQueue([]);
    }

    /// <summary>
    ///     Replaces <see cref="Comparison" /> with <see cref="NextComparison" />.
    /// </summary>
    /// <remarks>The objects that Revit hasn't read again have their previous values.</remarks>
    public void ShowNextComparison()
    {
        if (HasOutdatedQuantities || Comparison.ObjectCount != NextComparison.ObjectCount)
        {
            _previousComparison = null;
        }
        else if (Comparison.ReadCount >= (_previousComparison?.ReadCount ?? 0))
        {
            _previousComparison = Comparison;
        }

        HasOutdatedQuantities = false;
        Comparison = NextComparison;
    }

    /// <summary>
    ///     Removes the values that <see cref="Comparison" /> replaced.
    /// </summary>
    public void RemovePreviousValues()
    {
        _previousComparison = null;
    }

    /// <summary>
    ///     Replaces the values of a member that a person changed.
    /// </summary>
    /// <param name="key">The identifier of the member.</param>
    /// <param name="changedMembers">The member with its new value for the index of each changed object.</param>
    public void Change(MemberKey key, IReadOnlyDictionary<int, InspectedMember> changedMembers)
    {
        foreach (var comparison in new[] { Comparison, NextComparison, _previousComparison }.OfType<ObjectComparison>().Distinct())
        {
            comparison.Change(key, changedMembers);
        }
    }

    /// <summary>
    ///     Reads the values of objects that Revit didn't return.
    /// </summary>
    /// <param name="rows">The objects.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous reading.</returns>
    public Task ReadMissingAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
    {
        return _reader.ReadMissingAsync(rows, cancellationToken);
    }

    /// <summary>
    ///     Reads the descriptions of objects without their values.
    /// </summary>
    /// <param name="rows">The objects.</param>
    /// <param name="includesUnread"><see langword="true" /> to read each object; <see langword="false" /> to use the objects that Revit already returned.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the objects that Revit returned. The description of a single object contains its commands.
    /// </returns>
    public async Task<IReadOnlyList<InspectedObject>> DescribeAsync(IReadOnlyList<ItemRow> rows, bool includesUnread, CancellationToken cancellationToken)
    {
        return rows is [{ CanOpen: true } row] ? await _objectReader.DescribeAsync([row.ObjectId], cancellationToken) : await _reader.DescribeAsync(rows, includesUnread, cancellationToken);
    }

    /// <summary>
    ///     Shows the quantities with the digits that the settings select.
    /// </summary>
    public void UpdateNumbers()
    {
        foreach (var row in Rows)
        {
            row.UpdateNumbers(_objectReader.DecimalDigitCount);
        }
    }

    private ObjectComparison CreateComparison(MemberFilter filter)
    {
        return new ObjectComparison(Rows.Length) { Filter = filter };
    }

    private void SetQueue(ItemRow[] rows)
    {
        _queue = rows;
        _reader.SetQueue(rows);
    }
}
