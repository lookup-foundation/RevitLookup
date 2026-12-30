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

using RevitLookup.Descriptors.Elements;

namespace RevitLookup.Descriptors.Hosts;

internal sealed class CurtainGridDescriptor(CurtainGrid curtainGrid) : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<Document>
{
    private (ElementId U, ElementId V, string Name)[]? _cells;

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(CurtainGrid.Dispose)).Disable();
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator<Document> configuration)
    {
        configuration.Member(nameof(CurtainGrid.GetCell)).Resolve(ResolveGetCell);
        configuration.Member(nameof(CurtainGrid.GetPanel)).Resolve(ResolveGetPanel);
        return;

        IVariant ResolveGetCell(Document context)
        {
            return Variants.ForEach(GetCells(context), static cell => cell.Name, cell => curtainGrid.GetCell(cell.U, cell.V));
        }

        IVariant ResolveGetPanel(Document context)
        {
            var panels = GetCells(context).Select(cell => (cell.Name, Panel: curtainGrid.GetPanel(cell.U, cell.V))).Where(static item => item.Panel is not null).ToArray();
            return Variants.ForEach(panels, static item => item.Name, static item => item.Panel);
        }
    }

    /// <summary>
    ///     Returns the grid lines of each cell with the titles of these lines.
    /// </summary>
    /// <remarks>A cell at the border of the grid has the grid line <c>ElementId.InvalidElementId</c>.</remarks>
    private (ElementId U, ElementId V, string Name)[] GetCells(Document document)
    {
        return _cells ??= CreateCells();

        (ElementId U, ElementId V, string Name)[] CreateCells()
        {
            var uLines = DescribeLines(curtainGrid.GetUGridLineIds());
            var vLines = DescribeLines(curtainGrid.GetVGridLineIds());

            return uLines.SelectMany(_ => vLines, static (u, v) => (u.Id, v.Id, $"U {u.Title}, V {v.Title}")).ToArray();
        }

        (ElementId Id, string Title)[] DescribeLines(ICollection<ElementId> lineIds)
        {
            return [.. lineIds.Select(lineId => (lineId, ElementDescriptor.GetTitle(document, lineId))), (ElementId.InvalidElementId, "border")];
        }
    }
}
