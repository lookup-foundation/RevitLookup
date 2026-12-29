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

using Avalonia.Controls;
using Avalonia.Controls.DataGridSorting;

namespace RevitLookup.Desktop.Inspector.Comparison.Table;

/// <summary>
///     Shows the order of the objects in the headers of a <see cref="DataGrid" /> without a change of the rows.
/// </summary>
/// <remarks>The <see cref="ComparisonStep" /> sorts the objects by their values, because the text of a number has another order.</remarks>
internal sealed class StepSortingAdapter(ISortingModel model, Func<IEnumerable<DataGridColumn>> columnProvider) : DataGridSortingAdapter(model, columnProvider)
{
    /// <inheritdoc />
    protected override bool TryApplyModelToView(IReadOnlyList<SortingDescriptor> descriptors, IReadOnlyList<SortingDescriptor> previousDescriptors, out bool changed)
    {
        changed = false;

        return true;
    }

    /// <summary>
    ///     Creates a <see cref="StepSortingAdapter" /> for a table.
    /// </summary>
    internal sealed class Factory : IDataGridSortingAdapterFactory
    {
        /// <inheritdoc />
        public DataGridSortingAdapter Create(DataGrid grid, ISortingModel model)
        {
            return new StepSortingAdapter(model, () => grid.Columns);
        }
    }
}
