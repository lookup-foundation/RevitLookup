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

namespace RevitLookup.Descriptors.Geometry;

internal sealed class ReferenceDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<Document>
{
    private readonly Reference _reference;

    public ReferenceDescriptor(Reference reference)
    {
        _reference = reference;
        Name = reference.ElementReferenceType.ToString();
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Reference.Dispose)).Disable();
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator<Document> configuration)
    {
        configuration.Member(nameof(Reference.ConvertToStableRepresentation)).Resolve(context => _reference.ConvertToStableRepresentation(context));
        configuration.Extension(nameof(CurveByPointsUtils.GetFaceRegions)).Register(context => CurveByPointsUtils.GetFaceRegions(context, _reference));
    }
}
