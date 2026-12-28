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
using LookupEngine.Descriptors;

namespace RevitLookup.Descriptors;

/// <summary>
///     Represents the descriptors of all types that the add-in reads.
/// </summary>
internal static class AddinDescriptors
{
    /// <summary>
    ///     Gets the map of the system types, the types of the Revit API, and the types of the interface of Revit.
    /// </summary>
    public static DescriptorMap Default { get; } = DescriptorMap.Combine(SystemDescriptors.Default, RevitDescriptors.Default, RevitUiDescriptors.Default);
}
