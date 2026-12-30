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

namespace RevitLookup.Descriptors.Families;

internal sealed class FamilyDescriptor(Family family) : ElementDescriptor(family)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Family.Dispose)).Disable();

        configuration.Extension(nameof(FamilySizeTableManager.GetFamilySizeTableManager)).Register(() => FamilySizeTableManager.GetFamilySizeTableManager(family.Document, family.Id));
        configuration.Extension(nameof(FamilyUtils.GetProfileSymbols)).Register(ResolveGetProfileSymbols);
        configuration.Extension(nameof(LoadedFamilyIntegrityCheck.CheckFamily)).Register(() => LoadedFamilyIntegrityCheck.CheckFamily(family.Document, family.Id));
        configuration.Extension("CanBeConvertedToFaceHostBased").Register(() => FamilyUtils.FamilyCanConvertToFaceHostBased(family.Document, family.Id));
        configuration.Extension("ConvertToFaceHostBased").Map(nameof(FamilyUtils.ConvertFamilyToFaceHostBased)).NotSupported();

        var isAdaptiveComponentFamily = SafeEvaluate(() => AdaptiveComponentFamilyUtils.IsAdaptiveComponentFamily(family));
        configuration.Extension(nameof(AdaptiveComponentFamilyUtils.IsAdaptiveComponentFamily)).Register(() => isAdaptiveComponentFamily);
        if (isAdaptiveComponentFamily)
        {
            configuration.Extension(nameof(AdaptiveComponentFamilyUtils.GetNumberOfAdaptivePoints)).Register(() => AdaptiveComponentFamilyUtils.GetNumberOfAdaptivePoints(family));
            configuration.Extension(nameof(AdaptiveComponentFamilyUtils.GetNumberOfPlacementPoints)).Register(() => AdaptiveComponentFamilyUtils.GetNumberOfPlacementPoints(family));
            configuration.Extension(nameof(AdaptiveComponentFamilyUtils.GetNumberOfShapeHandlePoints)).Register(() => AdaptiveComponentFamilyUtils.GetNumberOfShapeHandlePoints(family));
        }

        return;

        IVariant ResolveGetProfileSymbols()
        {
            var usages = Enum.GetValues<ProfileFamilyUsage>();
            var variants = Variants.Values<ICollection<ElementId>>(usages.Length * 2);
            foreach (var usage in usages)
            {
                variants.Add(() => FamilyUtils.GetProfileSymbols(family.Document, usage, oneCurveLoopOnly: false), $"{usage}, with multiple curve loops");
                variants.Add(() => FamilyUtils.GetProfileSymbols(family.Document, usage, oneCurveLoopOnly: true), $"{usage}, with single curve loop");
            }

            return variants;
        }
    }
}
