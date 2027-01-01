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

using System.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using RevitLookup.Desktop.Inspector.Items;

namespace RevitLookup.Desktop.Inspector.Comparison.Table.Columns;

/// <summary>
///     Represents a column with the values of one member.
/// </summary>
internal sealed class MemberColumn : DataGridTemplateColumn
{
    private readonly double _valueWidth;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MemberColumn" /> class.
    /// </summary>
    /// <param name="step">The step with the set.</param>
    /// <param name="member">The member.</param>
    /// <param name="valueWidth">The width that the values and the name require.</param>
    public MemberColumn(ComparisonStep step, ComparedMemberRow member, double valueWidth)
    {
        _valueWidth = valueWidth;
        Width = new DataGridLength(valueWidth);
        Step = step;
        Member = member;
        ColumnKey = member.Values.Key;
        CellTemplate = new FuncDataTemplate<ItemRow>((_, _) => new ComparedCell(this), supportsRecycling: true);

        // The table sorts a column only if it knows how to compare the rows
        CanUserSort = true;
        CustomSortComparer = Comparer.Default;
        Header = member;
    }

    /// <summary>
    ///     Gets the step with the set.
    /// </summary>
    public ComparisonStep Step { get; private set; }

    /// <summary>
    ///     Gets the member.
    /// </summary>
    public ComparedMemberRow Member { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether a person changed the width.
    /// </summary>
    public bool IsResized => Math.Abs(Width.Value - _valueWidth) > double.Epsilon;

    /// <summary>
    ///     Shows the values of another set.
    /// </summary>
    /// <param name="step">The step with the set.</param>
    /// <param name="member">The same member in the set.</param>
    public void Show(ComparisonStep step, ComparedMemberRow member)
    {
        Step = step;
        Member = member;
        Header = member;
    }
}
