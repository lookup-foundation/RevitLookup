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

namespace RevitLookup.Descriptors.Schedules;

internal sealed class TableSectionDataDescriptor(TableSectionData section) : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<Document>
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(TableSectionData.Dispose)).Disable();
        configuration.Member(nameof(TableSectionData.RefreshData)).Defer();

        configuration.Member(nameof(TableSectionData.CanInsertRow)).Resolve(() => ForRows(section.CanInsertRow));
        configuration.Member(nameof(TableSectionData.CanRemoveRow)).Resolve(() => ForRows(section.CanRemoveRow));
        configuration.Member(nameof(TableSectionData.GetRowHeight)).Resolve(() => ForRows(section.GetRowHeight));
        configuration.Member(nameof(TableSectionData.GetRowHeightInPixels)).Resolve(() => ForRows(section.GetRowHeightInPixels));
        configuration.Member(nameof(TableSectionData.IsValidRowNumber)).Resolve(() => ForRows(section.IsValidRowNumber));

        configuration.Member(nameof(TableSectionData.CanInsertColumn)).Resolve(() => ForColumns(section.CanInsertColumn));
        configuration.Member(nameof(TableSectionData.CanRemoveColumn)).Resolve(() => ForColumns(section.CanRemoveColumn));
        configuration.Member(nameof(TableSectionData.GetColumnWidth)).Resolve(() => ForColumns(section.GetColumnWidth));
        configuration.Member(nameof(TableSectionData.GetColumnWidthInPixels)).Resolve(() => ForColumns(section.GetColumnWidthInPixels));
        configuration.Member(nameof(TableSectionData.IsValidColumnNumber)).Resolve(() => ForColumns(section.IsValidColumnNumber));
        configuration.Member(nameof(TableSectionData.GetCellCalculatedValue)).When(static parameters => parameters.Length == 1).Resolve(() => ForColumns(section.GetCellCalculatedValue));
        configuration.Member(nameof(TableSectionData.GetCellCombinedParameters)).When(static parameters => parameters.Length == 1).Resolve(() => ForColumns(section.GetCellCombinedParameters));
        configuration.Member(nameof(TableSectionData.GetCellType)).When(static parameters => parameters.Length == 1).Resolve(() => ForColumns(section.GetCellType));
        configuration.Member(nameof(TableSectionData.IsCellOverridden)).When(static parameters => parameters.Length == 1).Resolve(() => ForColumns(section.IsCellOverridden));

        configuration.Member(nameof(TableSectionData.AllowOverrideCellStyle)).Resolve(() => ForCells(section.AllowOverrideCellStyle));
        configuration.Member(nameof(TableSectionData.GetCellCalculatedValue)).When(static parameters => parameters.Length == 2).Resolve(() => ForCells(section.GetCellCalculatedValue));
        configuration.Member(nameof(TableSectionData.GetCellCombinedParameters)).When(static parameters => parameters.Length == 2).Resolve(() => ForCells(section.GetCellCombinedParameters));
        configuration.Member(nameof(TableSectionData.GetCellSpec)).Resolve(ResolveGetCellSpec);
        configuration.Member(nameof(TableSectionData.GetCellText)).Resolve(() => ForCells(section.GetCellText));
        configuration.Member(nameof(TableSectionData.GetCellType)).When(static parameters => parameters.Length == 2).Resolve(() => ForCells(section.GetCellType));
        configuration.Member(nameof(TableSectionData.GetMergedCell)).Resolve(() => ForCells(section.GetMergedCell));
        configuration.Member(nameof(TableSectionData.GetTableCellStyle)).Resolve(() => ForCells(section.GetTableCellStyle));
        configuration.Member(nameof(TableSectionData.IsCellFormattable)).Resolve(() => ForCells(section.IsCellFormattable));
        configuration.Member(nameof(TableSectionData.IsCellOverridden)).When(static parameters => parameters.Length == 2).Resolve(() => ForCells(section.IsCellOverridden));
        return;

        IVariant ResolveGetCellSpec()
        {
            var cells = section.GetCells();
            var variants = Variants.Values<ForgeTypeId>(cells.Length);
            foreach (var (row, column) in cells)
            {
                var specTypeId = section.GetCellSpec(row, column);
                if (!specTypeId.Empty())
                {
                    variants.Add(specTypeId, $"Row {row}, Column {column}: {LabelUtils.GetLabelForSpec(specTypeId)}");
                }
            }

            return variants;
        }
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator<Document> configuration)
    {
        configuration.Member(nameof(TableSectionData.GetCellCategoryId)).When(static parameters => parameters.Length == 1).Resolve(context => ForColumnIds(section.GetCellCategoryId, categoryId => Category.GetCategory(context, categoryId)?.Name));
        configuration.Member(nameof(TableSectionData.GetCellCategoryId)).When(static parameters => parameters.Length == 2).Resolve(context => ForCellIds(section.GetCellCategoryId, categoryId => Category.GetCategory(context, categoryId)?.Name));
        configuration.Member(nameof(TableSectionData.GetCellParamId)).When(static parameters => parameters.Length == 1).Resolve(context => ForColumnIds(section.GetCellParamId, parameterId => context.GetElement(parameterId)?.Name));
        configuration.Member(nameof(TableSectionData.GetCellParamId)).When(static parameters => parameters.Length == 2).Resolve(context => ForCellIds(section.GetCellParamId, parameterId => context.GetElement(parameterId)?.Name));
        configuration.Member(nameof(TableSectionData.GetCellFormatOptions)).When(static parameters => parameters.Length == 2).Resolve(context => ForColumns(column => section.GetCellFormatOptions(column, context)));
        configuration.Member(nameof(TableSectionData.GetCellFormatOptions)).When(static parameters => parameters.Length == 3).Resolve(context => ForCells((row, column) => section.GetCellFormatOptions(row, column, context)));
    }

    private IVariant ForRows<TResult>(Func<int, TResult> resolve)
    {
        return Variants.ForEach(section.GetRowNumbers(), static row => $"Row {row}", resolve);
    }

    private IVariant ForColumns<TResult>(Func<int, TResult> resolve)
    {
        return Variants.ForEach(section.GetColumnNumbers(), static column => $"Column {column}", resolve);
    }

    private IVariant ForCells<TResult>(Func<int, int, TResult> resolve)
    {
        return Variants.ForEach(section.GetCells(), static cell => $"Row {cell.Row}, Column {cell.Column}", cell => resolve(cell.Row, cell.Column));
    }

    private IVariant ForColumnIds(Func<int, ElementId> resolve, Func<ElementId, string?> getName)
    {
        var columns = section.GetColumnNumbers();
        var variants = Variants.Values<ElementId>(columns.Length);
        foreach (var column in columns)
        {
            var elementId = resolve(column);
            if (elementId != ElementId.InvalidElementId && getName(elementId) is { } name)
            {
                variants.Add(elementId, $"Column {column}: {name}");
            }
        }

        return variants;
    }

    private IVariant ForCellIds(Func<int, int, ElementId> resolve, Func<ElementId, string?> getName)
    {
        var cells = section.GetCells();
        var variants = Variants.Values<ElementId>(cells.Length);
        foreach (var (row, column) in cells)
        {
            var elementId = resolve(row, column);
            if (elementId != ElementId.InvalidElementId && getName(elementId) is { } name)
            {
                variants.Add(elementId, $"Row {row}, Column {column}: {name}");
            }
        }

        return variants;
    }
}
