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

using Autodesk.Revit.DB.Mechanical;
using RevitLookup.Descriptors.Elements;

namespace RevitLookup.Descriptors.Systems;

internal sealed class MepSystemDescriptor(MEPSystem mepSystem) : ElementDescriptor(mepSystem)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(MEPSystem.Dispose)).Disable();
        configuration.Member(nameof(MEPSystem.GetSectionByIndex)).Resolve(() => Variants.ForRange(mepSystem.SectionsCount, mepSystem.GetSectionByIndex));
        configuration.Member(nameof(MEPSystem.GetSectionByNumber)).Resolve(ResolveGetSectionByNumber);
        return;

        IVariant ResolveGetSectionByNumber()
        {
            var numbers = Enumerable.Range(0, mepSystem.SectionsCount).Select(index => mepSystem.GetSectionByIndex(index).Number).ToArray();
            return Variants.ForEach<int, MEPSection>(numbers, static number => $"Number {number}", mepSystem.GetSectionByNumber);
        }
    }
}
