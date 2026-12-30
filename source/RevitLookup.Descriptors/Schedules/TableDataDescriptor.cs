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

internal sealed class TableDataDescriptor(TableData tableData) : Descriptor, IDescriptorConfigurator
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(TableData.Dispose)).Disable();
        configuration.Member(nameof(TableData.GetSectionData))
            .When(static parameters => parameters.Length == 1 && parameters[0].ParameterType == typeof(SectionType))
            .Resolve(() => Variants.ForEnum<SectionType, TableSectionData>(tableData.GetSectionData));
        configuration.Member(nameof(TableData.GetSectionData))
            .When(static parameters => parameters.Length == 1 && parameters[0].ParameterType == typeof(int))
            .Resolve(() => Variants.ForRange("Section", tableData.NumberOfSections, tableData.GetSectionData));
        configuration.Member(nameof(TableData.IsValidZoomLevel)).Resolve(ResolveIsValidZoomLevel);
        return;

        IVariant ResolveIsValidZoomLevel()
        {
            // Revit has no member that returns the range, therefore the search ends after a sequence of invalid levels
            const int maximumInvalidSequence = 50;

            var variants = Variants.Values<bool>(512);
            for (int zoomLevel = 0, invalidSequence = 0; invalidSequence < maximumInvalidSequence; zoomLevel++)
            {
                if (tableData.IsValidZoomLevel(zoomLevel))
                {
                    variants.Add(true, $"Zoom level {zoomLevel}");
                    invalidSequence = 0;
                }
                else
                {
                    invalidSequence++;
                }
            }

            return variants;
        }
    }
}
