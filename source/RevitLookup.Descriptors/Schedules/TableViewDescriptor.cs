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

using Autodesk.Revit.DB.Electrical;
using RevitLookup.Descriptors.Elements;

namespace RevitLookup.Descriptors.Schedules;

internal sealed class TableViewDescriptor(TableView tableView) : ElementDescriptor(tableView)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(TableView.Dispose)).Disable();
        configuration.Member(nameof(TableView.GetAvailableParameters)).Resolve(() => Variants.ForCategories(tableView.Document, categoryId => TableView.GetAvailableParameters(tableView.Document, categoryId)));
        configuration.Member(nameof(TableView.IsValidSectionType)).Resolve(() => Variants.ForEnum<SectionType, bool>(tableView.IsValidSectionType));
        configuration.Member(nameof(TableView.GetCalculatedValueName)).Resolve(() => ForCells(tableView.GetCalculatedValueName));
        configuration.Member(nameof(TableView.GetCalculatedValueText)).Resolve(() => ForCells(tableView.GetCalculatedValueText));
        configuration.Member(nameof(TableView.GetCellText)).Resolve(() => ForCells(tableView.GetCellText));
    }

    private IVariant ForCells(Func<SectionType, int, int, string> resolve)
    {
        TableData tableData = tableView switch
        {
            ViewSchedule viewSchedule => viewSchedule.GetTableData(),
            PanelScheduleView panelScheduleView => panelScheduleView.GetTableData(),
            _ => throw new NotSupportedException($"The type '{tableView.GetType().FullName}' has no known method that returns the table data.")
        };

        var cells = new List<(SectionType SectionType, int Row, int Column)>();
        foreach (var sectionType in Enum.GetValues<SectionType>())
        {
            if (tableData.GetSectionData(sectionType) is { } section)
            {
                cells.AddRange(section.GetCells().Select(cell => (sectionType, cell.Row, cell.Column)));
            }
        }

        return Variants.ForEach(cells, static cell => $"{cell.SectionType}, row {cell.Row}, column {cell.Column}", cell => resolve(cell.SectionType, cell.Row, cell.Column));
    }
}
