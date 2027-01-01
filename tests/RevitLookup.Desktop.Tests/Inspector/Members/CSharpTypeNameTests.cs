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

using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Tests.Inspector.Members;

internal sealed class CSharpTypeNameTests
{
    [Test]
    [Arguments("Autodesk.Revit.DB.Wall", "Wall")]
    [Arguments("System.Boolean", "bool")]
    [Arguments("System.Double[]", "double[]")]
    [Arguments("System.Int32[,]", "int[,]")]
    [Arguments("System.Collections.Generic.IList`1[Autodesk.Revit.DB.ElementId]", "IList<ElementId>")]
    [Arguments("System.Collections.Generic.IDictionary`2[System.String,System.Collections.Generic.ISet`1[Autodesk.Revit.DB.ElementId]]", "IDictionary<string, ISet<ElementId>>")]
    [Arguments("Autodesk.Revit.DB.XYZ&", "XYZ")]
    [Arguments("Wall", "Wall")]
    [Arguments("System.Collections.Generic.Dictionary`2+KeyCollection[System.String,System.Int32]", "KeyCollection<string, int>")]
    public async Task FormatShort_FullName_ReturnsNameOfLanguage(string fullName, string expectedName)
    {
        // Act
        var name = CSharpTypeName.FormatShort(fullName);

        // Assert
        await Assert.That(name).IsEqualTo(expectedName);
    }
}
