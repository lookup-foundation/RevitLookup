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

namespace RevitLookup.Descriptors.Measurement;

internal sealed class UnitsDescriptor(Units units) : Descriptor, IDescriptorConfigurator
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Units.Dispose)).Disable();
        configuration.Member(nameof(Units.GetFormatOptions)).Resolve(ResolveGetFormatOptions);

        configuration.Extension(nameof(UnitFormatUtils.Format)).NotSupported();
        configuration.Extension(nameof(UnitFormatUtils.TryParse)).NotSupported();
        return;

        IVariant ResolveGetFormatOptions()
        {
#if REVIT2022_OR_GREATER
            var specTypeIds = UnitUtils.GetAllMeasurableSpecs();
#else
            var specTypeIds = UnitUtils.GetAllSpecs();
#endif
            var specs = specTypeIds.Select(static specTypeId => (TypeId: specTypeId, Label: LabelUtils.GetLabelForSpec(specTypeId))).ToArray();
            var repeatedLabels = specs.GroupBy(static spec => spec.Label).Where(static group => group.Count() > 1).Select(static group => group.Key).ToHashSet();

            return Variants.ForEach(specs, spec => repeatedLabels.Contains(spec.Label) ? $"{spec.Label}, {GetDisciplineLabel(spec.TypeId)}" : spec.Label, spec => units.GetFormatOptions(spec.TypeId));
        }

        static string GetDisciplineLabel(ForgeTypeId specTypeId)
        {
#if REVIT2022_OR_GREATER
            return LabelUtils.GetLabelForDiscipline(UnitUtils.GetDiscipline(specTypeId));
#else
            return UnitUtils.GetUnitGroup(specTypeId).ToString();
#endif
        }
    }
}
