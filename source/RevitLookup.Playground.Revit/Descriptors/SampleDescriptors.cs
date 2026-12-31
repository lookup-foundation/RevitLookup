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

using Autodesk.RevitSamples;
using LookupEngine.Descriptors;

namespace RevitLookup.Playground.Revit.Descriptors;

/// <summary>
///     Describes the classes of the emulated Revit.
/// </summary>
internal static class SampleDescriptors
{
    private static readonly (ElementId Id, string Name)[] Segments = [(MethodSample.DuctId, "Duct"), (new ElementId(2L), "Fitting"), (MethodSample.FlexDuctId, "Flex Duct")];

    /// <summary>
    ///     Gets the map of the classes of .NET and of the emulated Revit.
    /// </summary>
    public static DescriptorMap Default { get; } = DescriptorMap.Combine(SystemDescriptors.Default, ElementDescriptors.Default, GeometryDescriptors.Default, ApplicationDescriptors.Default, new DescriptorMapBuilder()
        .Add<IDisposable>(static _ => new SampleDescriptor())
        .Add<EnumerableSample>(static sample => new SampleCollectionDescriptor(sample, sample.Name))
        .Add<MethodSample>(static sample => new SampleDescriptor
        {
            ConfigureMembers = members =>
            {
                members.Member(nameof(MethodSample.GetDisabledText)).Disable();
                members.Member(nameof(MethodSample.GetDeferredNumber)).Defer(() => sample.GetDeferredNumber());
                members.Member(nameof(MethodSample.GetTextSlowly)).Defer(sample.GetTextSlowly);
                members.Member(nameof(MethodSample.GetNextDay)).Resolve(() => SampleVariants.Create(Enum.GetValues<DayOfWeek>(), static day => $"{day}", sample.GetNextDay));
                members.Member(nameof(MethodSample.GetSegmentLength)).Resolve(() => SampleVariants.Create(Segments, static segment => segment.Name, segment => sample.GetSegmentLength(segment.Id)));
                members.Extension("CountWords").Register(() => sample.Text.Split(' ').Length);
                members.Extension("IncreaseCallCount").Defer(() => { sample.CallCount++; });
            }
        })
        .Build());
}
