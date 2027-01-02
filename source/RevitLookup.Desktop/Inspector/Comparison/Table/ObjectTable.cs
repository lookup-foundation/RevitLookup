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
using RevitLookup.Desktop.Inspector.Items;

namespace RevitLookup.Desktop.Inspector.Comparison.Table;

/// <summary>
///     Arranges the objects and the members of a set in a table.
/// </summary>
/// <param name="step">The step with the set.</param>
/// <param name="comparisonState">The choices of a person for the columns.</param>
internal sealed partial class ObjectTable(ComparisonStep step, ComparisonState comparisonState) : ObservableObject
{
    private ItemRow[] _rows = [];

    /// <summary>
    ///     The objects in the order of the table, or <see langword="null" /> if the values or the order changed.
    /// </summary>
    private ItemRow[]? _orderedRows;

    /// <summary>
    ///     Gets the members that the table shows as columns.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<ComparedMemberRow> Columns { get; private set; } = [];

    /// <summary>
    ///     Gets the members that a person can select as columns.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FoundColumns))]
    public partial IReadOnlyList<ComparedMemberRow> AvailableColumns { get; private set; } = [];

    /// <summary>
    ///     Gets or sets the text that selects <see cref="FoundColumns" />.
    /// </summary>
    /// <value>An empty text selects each member.</value>
    public string ColumnSearchText
    {
        get => comparisonState.ColumnSearchText;
        set
        {
            if (SetProperty(comparisonState.ColumnSearchText, value, comparisonState, static (state, text) => state.ColumnSearchText = text))
            {
                OnPropertyChanged(nameof(FoundColumns));
            }
        }
    }

    /// <summary>
    ///     Gets the members of <see cref="AvailableColumns" /> whose names contain <see cref="ColumnSearchText" />.
    /// </summary>
    public IReadOnlyList<ComparedMemberRow> FoundColumns => [.. AvailableColumns.Where(member => member.Name.Contains(ColumnSearchText, StringComparison.CurrentCultureIgnoreCase))];

    /// <summary>
    ///     Gets or sets the object whose cell shows the field that changes the values of the selected objects, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    public partial ItemRow? EditedRow { get; set; }

    /// <summary>
    ///     Gets the order of the objects, or <see langword="null" /> for the order of the set.
    /// </summary>
    public RowOrder? Order { get; private set; }

    /// <summary>
    ///     Gets or sets the member in the current cell, or <see langword="null" /> for the name of the object.
    /// </summary>
    /// <remarks>If one object is selected, the command Copy Value copies only this value.</remarks>
    public ComparedMemberRow? CurrentMember { get; set; }

    /// <summary>
    ///     Gets or sets the scroll position for the return to the step.
    /// </summary>
    public double ScrollOffset { get; set; }

    /// <summary>
    ///     Replaces the objects.
    /// </summary>
    /// <param name="rows">The objects in the order of the set.</param>
    public void Show(ItemRow[] rows)
    {
        _orderedRows = rows.Length == _rows.Length && _orderedRows is not null ? [.._orderedRows.Select(row => rows[row.Index])] : null;
        _rows = rows;
    }

    /// <summary>
    ///     Finds the objects whose names or descriptions contain a text.
    /// </summary>
    /// <param name="searchText">The text, or an empty text for all objects.</param>
    /// <returns>The objects in the order of the table.</returns>
    public IReadOnlyList<ItemRow> Find(string searchText)
    {
        _orderedRows ??= Order is { } order ? order.Sort(_rows, step.Comparison) : _rows;

        return searchText.Length == 0 ? _orderedRows : _orderedRows.Where(row => row.Matches(searchText)).ToArray();
    }

    /// <summary>
    ///     Sorts the objects.
    /// </summary>
    /// <param name="order">The order, or <see langword="null" /> for the order of the set.</param>
    public void Sort(RowOrder? order)
    {
        if (order == Order)
        {
            return;
        }

        Order = order;
        SortAgain();
        step.UpdateRows();
    }

    /// <summary>
    ///     Applies <see cref="Order" /> to the current values during the next call of <see cref="Find" />.
    /// </summary>
    public void SortAgain()
    {
        _orderedRows = null;
    }

    /// <summary>
    ///     Selects the columns.
    /// </summary>
    /// <param name="members">The members in the order of the list.</param>
    public void ShowColumns(IReadOnlyList<ComparedMemberRow> members)
    {
        var columns = comparisonState.Columns.ApplyMoves(members.Where(IsColumn));

        if (!members.SequenceEqual(AvailableColumns))
        {
            AvailableColumns = members;
        }

        if (columns.SequenceEqual(Columns))
        {
            return;
        }

        Columns = columns;

        foreach (var member in members)
        {
            member.UpdateColumn();
        }
    }

    /// <summary>
    ///     Determines whether the table has a column for a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true" /> if the table shows the member; otherwise, <see langword="false" />.</returns>
    public bool IsColumn(ComparedMemberRow member)
    {
        return comparisonState.Columns.FindChoice(member.Values.Key) ?? (member.IsPinned || step.FindRetainedPosition(member) is not null || (comparisonState.HasCommonValues || member.Values.IsDifferent) && !HasObjectNames(member));
    }

    /// <summary>
    ///     Shows or hides a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="isVisible"><see langword="true" /> to show the member; <see langword="false" /> to hide it.</param>
    public void SetColumnVisibility(ComparedMemberRow member, bool isVisible)
    {
        comparisonState.SetColumnVisibility(member.Values.Key, isVisible);
    }

    /// <summary>
    ///     Determines whether the column of a member repeats the names in the first column.
    /// </summary>
    private bool HasObjectNames(ComparedMemberRow member)
    {
        var comparison = step.Comparison;

        return comparison.ReadCount > 0 && _rows.Where(row => comparison.IsRead(row.Index)).All(row => comparison.Find(row.Index, member.Values.Key)?.Text == row.Name);
    }
}
