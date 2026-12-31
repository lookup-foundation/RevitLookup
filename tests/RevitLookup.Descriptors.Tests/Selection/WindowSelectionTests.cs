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

using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Tests.Selection;
using RevitLookup.Inspection.Objects;

namespace RevitLookup.Descriptors.Tests.Selection;

[InheritsTests]
internal sealed class WindowSelectionTests : RevitSelectionContract<Document>
{
    protected override IRevitSelection<Document> Selection => Project.Services.GetRequiredService<IRevitSelection<Document>>();
    protected override (InspectedSource<Document> Element, InspectedSource<Document> Type) Sources => (CreateSource(Project.Wall), CreateSource(Project.Wall.WallType));
#if REVIT2023_OR_GREATER
    protected override InspectedSource<Document>? Geometry => field ??= new InspectedSource<Document>(FindFace(Project.Wall), Project.Document, "Face");
    protected override InspectedSource<Document>? LinkedElement => field ??= CreateSource(WindowProject.FindWall(Project.CreateLink().GetLinkDocument()));
#else
    protected override InspectedSource<Document>? Geometry => null;
    protected override InspectedSource<Document>? LinkedElement => null;
#endif

    private static InspectedSource<Document> CreateSource(Element element)
    {
        return new InspectedSource<Document>(element, element.Document, $"{element.Id.ToInt64()}");
    }
#if REVIT2023_OR_GREATER

    private static Face FindFace(Element element)
    {
        return element.get_Geometry(new Options { ComputeReferences = true }).OfType<Solid>().SelectMany(static solid => solid.Faces.Cast<Face>()).First();
    }
#endif
}
