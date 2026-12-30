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

internal sealed class PanelDescriptor(Panel panel) : ElementDescriptor(panel)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Panel.Dispose)).Disable();
        configuration.Member(nameof(Panel.GetRefGridLines)).Resolve(ResolveGetRefGridLines);
        return;

        IVariant ResolveGetRefGridLines()
        {
            ElementId? uLineId = null;
            ElementId? vLineId = null;
            panel.GetRefGridLines(ref uLineId, ref vLineId);

            return Variants.Values<ElementId>(2)
                .Add(uLineId, "U grid line")
                .Add(vLineId, "V grid line");
        }
    }
}
