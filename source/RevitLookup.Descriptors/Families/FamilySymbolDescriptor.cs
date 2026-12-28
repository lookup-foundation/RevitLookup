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

using Autodesk.Revit.DB.Structure.StructuralSections;
using RevitLookup.Descriptors.Elements;

namespace RevitLookup.Descriptors.Families;

internal sealed class FamilySymbolDescriptor(FamilySymbol familySymbol) : ElementDescriptor(familySymbol)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(FamilySymbol.Dispose)).Disable();
        configuration.Extension(nameof(StructuralSectionUtils.SetStructuralSection)).NotSupported();

        var isAdaptiveFamilySymbol = SafeEvaluate(() => AdaptiveComponentInstanceUtils.IsAdaptiveFamilySymbol(familySymbol));
        configuration.Extension(nameof(AdaptiveComponentInstanceUtils.IsAdaptiveFamilySymbol)).Register(() => isAdaptiveFamilySymbol);
        if (isAdaptiveFamilySymbol)
        {
            configuration.Extension(nameof(AdaptiveComponentInstanceUtils.CreateAdaptiveComponentInstance)).NotSupported();
        }
    }
}
