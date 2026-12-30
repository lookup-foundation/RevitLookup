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

using Autodesk.Revit.DB;
using Autodesk.RevitSamples;
using RevitLookup.Descriptors;

namespace RevitLookup.Playground.Revit.Samples;

/// <summary>
///     Configures the methods of a sample, and adds members that its class doesn't declare.
/// </summary>
/// <param name="sample">The sample.</param>
internal sealed class MethodSampleDescriptor(MethodSample sample) : Descriptor, IDescriptorConfigurator
{
    private static readonly (ElementId Id, string Name)[] Segments = [(MethodSample.DuctId, "Duct"), (new ElementId(2L), "Fitting"), (MethodSample.FlexDuctId, "Flex Duct")];

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(MethodSample.GetDisabledText)).Disable();
        configuration.Member(nameof(MethodSample.GetDeferredNumber)).Defer(() => sample.GetDeferredNumber());
        configuration.Member(nameof(MethodSample.GetTextSlowly)).Defer(sample.GetTextSlowly);
        configuration.Member(nameof(MethodSample.GetNextDay)).Resolve(() => Variants.ForEnum<DayOfWeek, DayOfWeek>(sample.GetNextDay));
        configuration.Member(nameof(MethodSample.GetSegmentLength)).Resolve(() => Variants.ForEach(Segments, static segment => segment.Name, segment => sample.GetSegmentLength(segment.Id)));
        configuration.Extension("CountWords").Register(() => sample.Text.Split(' ').Length);
        configuration.Extension("IncreaseCallCount").Defer(() => { sample.CallCount++; });
    }
}
