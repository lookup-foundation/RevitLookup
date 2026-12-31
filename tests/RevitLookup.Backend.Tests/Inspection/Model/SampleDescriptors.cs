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

using LookupEngine.Abstractions.Decomposition;

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Provides the descriptors of the sample types.
/// </summary>
internal static class SampleDescriptors
{
    /// <summary>
    ///     Gets the descriptors of <see cref="SampleRule" /> and <see cref="SampleRibbonPart" />.
    /// </summary>
    public static DescriptorMap Revit { get; } = new DescriptorMapBuilder()
        .Add<SampleRule>(static rule => new SampleRuleDescriptor(rule))
        .Add<SampleRibbonPart>(static part => new SampleRibbonPartDescriptor(part))
        .Build();
}
