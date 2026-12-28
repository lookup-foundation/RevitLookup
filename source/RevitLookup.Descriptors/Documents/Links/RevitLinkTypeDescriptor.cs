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

using RevitLookup.Descriptors.Elements;

namespace RevitLookup.Descriptors.Documents.Links;

internal sealed class RevitLinkTypeDescriptor(RevitLinkType linkType) : ElementDescriptor(linkType)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(RevitLinkType.Dispose)).Disable();
        configuration.Member(nameof(RevitLinkType.Load)).Defer();
        configuration.Member(nameof(RevitLinkType.Reload)).Defer();
        configuration.Member(nameof(RevitLinkType.IsLoaded)).Resolve(() => RevitLinkType.IsLoaded(linkType.Document, linkType.Id));

        // Revit removes the local unload of the link and requires a document without an open transaction
        configuration.Member(nameof(RevitLinkType.RevertLocalUnloadStatus)).Disable();
    }
}
