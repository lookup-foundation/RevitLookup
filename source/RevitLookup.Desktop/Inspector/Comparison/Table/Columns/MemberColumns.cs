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
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Inspector.Comparison.Table.Columns;

/// <summary>
///     Shows the members of a set as columns of a <see cref="DataGrid" /> and determines their widths.
/// </summary>
/// <param name="table">The table. Its first column contains the names of the objects.</param>
/// <param name="objectRows">The rows of the table.</param>
internal sealed class MemberColumns(DataGrid table, ObjectRows objectRows)
{
    /// <summary>
    ///     The smallest width of a column.
    /// </summary>
    private const double MinWidth = 96;

    /// <summary>
    ///     The largest width of a column that its values set.
    /// </summary>
    private const double MaxWidth = 300;

    /// <summary>
    ///     The width of the padding and of the place for the sorting icon in the header of the theme.
    /// </summary>
    private const double HeaderPadding = 44;

    /// <summary>
    ///     The width of the margin of a cell and of the padding of a value with a background.
    /// </summary>
    private const double CellPadding = 32;

    /// <summary>
    ///     The number of the texts whose width determines the width of a column.
    /// </summary>
    private const int MeasuredTextCount = 4;

    private static readonly FuncDataTemplate<ComparedMemberRow> HeaderTemplate = new((_, _) => new ColumnHeaderView());

    private readonly Dictionary<MemberKey, MemberColumn> _columns = [];

    /// <summary>
    ///     The widths that a person set for the columns that the table doesn't show.
    /// </summary>
    private readonly Dictionary<MemberKey, DataGridLength> _resizedWidths = [];

    /// <summary>
    ///     Gets the column with the names of the objects.
    /// </summary>
    public DataGridColumn NameColumn => table.Columns[0];

    /// <summary>
    ///     Gets a value indicating whether <see cref="Show" /> changes the columns at the moment.
    /// </summary>
    public bool IsUpdating { get; private set; }

    /// <summary>
    ///     Shows the columns of a set.
    /// </summary>
    /// <param name="step">The step with the set.</param>
    /// <returns><see langword="true" /> if the table created its rows again; otherwise, <see langword="false" />.</returns>
    /// <remarks>
    ///     A column of the previous set with the same member remains in the table with its width.
    ///     If the table removes a column, it creates its rows again and loses the selection and the scroll position.
    /// </remarks>
    public bool Show(ComparisonStep step)
    {
        var members = step.Table.Columns;
        var keys = members.Select(member => member.Values.Key).ToHashSet();
        var removedColumns = _columns.Where(column => !keys.Contains(column.Key)).ToArray();

        IsUpdating = true;
        if (removedColumns.Length > 0)
        {
            // When the table clears a row, it finds the cell under the pointer by the index of its column
            objectRows.Reset();
        }

        foreach (var (key, column) in removedColumns)
        {
            if (column.IsResized)
            {
                _resizedWidths[key] = column.Width;
            }

            table.Columns.Remove(column);
            _columns.Remove(key);
        }

        if (objectRows.Count == 0 && members.Any(member => !_columns.ContainsKey(member.Values.Key)))
        {
            // ProDataGrid 12.2.0.1 doesn't add the cells of a new column to the recycled rows of an empty table, and the next new column throws an exception
            table.ItemsSource = null!;
            table.ItemsSource = objectRows;
        }

        foreach (var (index, member) in members.Index())
        {
            if (_columns.TryGetValue(member.Values.Key, out var column))
            {
                column.Show(step, member);
            }
            else
            {
                column = Create(step, member);
                _columns[member.Values.Key] = column;
                table.Columns.Add(column);
            }

            if (column.DisplayIndex != index + 1)
            {
                column.DisplayIndex = index + 1;
            }
        }

        IsUpdating = false;

        return removedColumns.Length > 0;
    }

    /// <summary>
    ///     Finds the column on the left side of another one.
    /// </summary>
    /// <param name="column">The other column.</param>
    /// <returns>The column, or <see langword="null" /> if only the names of the objects are on the left side.</returns>
    public MemberColumn? FindPrevious(MemberColumn column)
    {
        return _columns.Values.Where(otherColumn => otherColumn.DisplayIndex < column.DisplayIndex).MaxBy(otherColumn => otherColumn.DisplayIndex);
    }

    /// <summary>
    ///     Increases the width of <see cref="NameColumn" /> to the width of the longest names.
    /// </summary>
    /// <param name="rows">The objects.</param>
    /// <remarks>The table has the same names after a sorting and a search.</remarks>
    public void UpdateNameWidth(IReadOnlyList<ItemRow> rows)
    {
        var longestRows = rows.OrderByDescending(row => row.Name.Length + (row.Content?.Description?.Length ?? 0)).Take(MeasuredTextCount);
        var width = GetWidth((string)NameColumn.Header!, longestRows.Select(row => $"{row.Name}  {row.Content?.Description}"));

        if (NameColumn.Width.IsAuto || NameColumn.Width.Value < width)
        {
            NameColumn.Width = new DataGridLength(width);
        }
    }

    private MemberColumn Create(ComparisonStep step, ComparedMemberRow member)
    {
        var longestTexts = member.Values.Frequencies.OrderByDescending(frequency => frequency.Text?.Length).Take(MeasuredTextCount).Select(member.Distribution.FormatValue);
        var column = new MemberColumn(step, member, GetWidth(member.Name, longestTexts)) { HeaderTemplate = HeaderTemplate };

        if (_resizedWidths.TryGetValue(member.Values.Key, out var width))
        {
            column.Width = width;
        }

        return column;
    }

    private double GetWidth(string header, IEnumerable<string> texts)
    {
        var textWidth = texts.OrderByDescending(text => text.Length).Take(MeasuredTextCount).Select(text => Measure(text, FontWeight.Normal)).Append(0).Max();

        return Math.Clamp(Math.Max(textWidth + CellPadding, Measure(header, FontWeight.SemiBold) + HeaderPadding), MinWidth, MaxWidth);
    }

    private double Measure(string text, FontWeight weight)
    {
        return Math.Ceiling(new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(table.FontFamily, weight: weight), table.FontSize, foreground: null).WidthIncludingTrailingWhitespace);
    }
}
