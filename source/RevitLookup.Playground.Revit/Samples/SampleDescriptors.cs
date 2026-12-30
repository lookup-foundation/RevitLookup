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

namespace RevitLookup.Playground.Revit.Samples;

/// <summary>
///     Represents the descriptors of the samples.
/// </summary>
internal static class SampleDescriptors
{
    /// <summary>
    ///     Gets the map of the classes that exist only in the emulator.
    /// </summary>
    public static DescriptorMap Default { get; } = new DescriptorMapBuilder()
        .Add<MethodSample>(static sample => new MethodSampleDescriptor(sample))
        .Add<EnumerableSample>(static sample => new EnumerableSampleDescriptor(sample))
        .Build();
}
