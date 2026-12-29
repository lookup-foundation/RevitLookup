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

using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Descriptors;

namespace RevitLookup.Descriptors.Sample;

/// <summary>
///     Opens a report with the members of the selected element with the descriptors of the package and of the sample.
/// </summary>
[Transaction(TransactionMode.ReadOnly)]
public sealed class ReadElementWithSampleDescriptorsCommand : IExternalCommand
{
    private static readonly DescriptorMap SampleDescriptors = new DescriptorMapBuilder()
        .Add<Wall>(static wall => new SampleWallDescriptor(wall))
        .Build();

    private static readonly DescriptorMap Descriptors = DescriptorMap.Combine(SystemDescriptors.Default, RevitDescriptors.Default, SampleDescriptors);

    /// <inheritdoc />
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        return ElementReport.Open(commandData.Application.ActiveUIDocument, Descriptors, ref message);
    }
}
