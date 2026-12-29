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

using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Contracts.Tests.Inspection;

internal sealed class TypeNameTests
{
    [Test]
    [Arguments("System.Double", "Double")]
    [Arguments("System.String[]", "String[]")]
    [Arguments("System.Double[,]", "Double[,]")]
    [Arguments("Autodesk.Revit.DB.Document+DocumentAbortOpenStatus", "DocumentAbortOpenStatus")]
    [Arguments("System.Collections.Generic.IList`1[Autodesk.Revit.DB.ElementId]", "IList<ElementId>")]
    [Arguments("System.Collections.Generic.ISet`1[System.Nullable`1[System.Int32]]&", "ISet<Nullable<Int32>>")]
    [Arguments("System.Collections.Generic.IDictionary`2[System.String,System.Collections.Generic.IList`1[System.Int32[]]]", "IDictionary<String, IList<Int32[]>>")]
    public async Task Shorten_FullName_ReturnsNameWithoutNamespaces(string fullName, string expectedName)
    {
        await Assert.That(TypeName.Shorten(fullName)).IsEqualTo(expectedName);
    }
}
