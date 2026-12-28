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

#if REVIT2024_OR_GREATER
using Autodesk.Revit.DB.Mechanical;
#endif
using CreationDocument = Autodesk.Revit.Creation.Document;

namespace RevitLookup.Descriptors.Documents;

internal sealed class DocumentCreationDescriptor : Descriptor, IDescriptorConfigurator
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(CreationDocument.Dispose)).Disable();
#if REVIT2024_OR_GREATER
        configuration.Extension("NewDuctworkStiffener").Map(nameof(MEPSupportUtils.CreateDuctworkStiffener)).NotSupported();
#endif
    }
}
