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

namespace RevitLookup.Descriptors.Hosts;

internal sealed class CurtainGridDescriptor(CurtainGrid curtainGrid) : Descriptor, IDescriptorConfigurator
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(CurtainGrid.Dispose)).Disable();
        configuration.Member(nameof(CurtainGrid.GetCell)).Resolve(ResolveGetCell);
        configuration.Member(nameof(CurtainGrid.GetPanel)).Resolve(ResolveGetPanel);
        return;

        IVariant ResolveGetCell()
        {
            return Variants.ForEach(GetGridLinePairs(), static pair => $"U {pair.U}, V {pair.V}", pair => curtainGrid.GetCell(pair.U, pair.V));
        }

        IVariant ResolveGetPanel()
        {
            var pairs = GetGridLinePairs();
            var variants = Variants.Values<Element>(pairs.Length);

            foreach (var (u, v) in pairs)
            {
                if (curtainGrid.GetPanel(u, v) is { } panel)
                {
                    variants.Add(panel, $"U {u}, V {v} - {panel.Name}, ID{panel.Id}");
                }
            }

            return variants;
        }
    }

    /// <summary>
    ///     Returns the grid lines that bound each cell.
    /// </summary>
    /// <remarks>A cell at the edge of the grid has <see cref="ElementId.InvalidElementId" /> in place of a grid line.</remarks>
    private (ElementId U, ElementId V)[] GetGridLinePairs()
    {
        var uLineIds = curtainGrid.GetUGridLineIds().Append(ElementId.InvalidElementId);
        var vLineIds = curtainGrid.GetVGridLineIds().Append(ElementId.InvalidElementId).ToArray();

        return uLineIds.SelectMany(_ => vLineIds, static (u, v) => (u, v)).ToArray();
    }
}
