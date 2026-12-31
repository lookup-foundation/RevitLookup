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

using Autodesk.Revit.DB.ExternalService;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Backend.Geometry;
using RevitLookup.Backend.Tests.Geometry;
using RevitLookup.Geometry.Rendering;

namespace RevitLookup.Descriptors.Tests.Geometry;

[InheritsTests]
internal sealed class RevitViewsTests : RevitViewsContract<Document>
{
    private Document _linkedDocument = null!;

    protected override IRevitViews<Document> Views => Project.Services.GetRequiredService<IRevitViews<Document>>();
    protected override (Document Active, Document Linked) Documents => (Project.Document, _linkedDocument);

    protected override int ShapeCount
    {
        get
        {
            var service = (MultiServerService)ExternalServiceRegistry.GetService(ExternalServices.BuiltInExternalServices.DirectContext3DService);

            return service.GetActiveServerIds().Count(id => service.GetServer(id) is ShapeServer server && server.CanExecute(Project.Document.ActiveView));
        }
    }

    [Before(Test)]
    public void LinkDocument()
    {
        _linkedDocument = Project.CreateLink().GetLinkDocument();
    }
}
