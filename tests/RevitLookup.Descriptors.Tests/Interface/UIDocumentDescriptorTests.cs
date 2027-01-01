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

using Autodesk.Revit.UI;
using LookupEngine;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Enums;
using LookupEngine.Options;
using Nice3point.TUnit.Revit;

namespace RevitLookup.Descriptors.Tests.Interface;

internal sealed class UIDocumentDescriptorTests : RevitApiUiTest
{
    private readonly string _documentPath = Path.Combine(Path.GetTempPath(), $"RevitLookup.Descriptors.Tests.{Guid.NewGuid()}.rvt");

    [Before(Test)]
    public void SaveDocument()
    {
        var document = UiApplication.Application.NewProjectDocument(UnitSystem.Metric);
        document.SaveAs(_documentPath);
        document.Close(saveModified: false);
    }

    [Test]
    public async Task Decompose_UiDocument_DisablesMembersThatStopRevit()
    {
        // Arrange
        var uiDocument = UiApplication.OpenAndActivateDocument(_documentPath);

        // Act
        var document = Decompose(uiDocument);
        var selection = Decompose(uiDocument.Selection);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(document.GetMember(nameof(UIDocument.SaveAndClose)).State).IsEqualTo(MemberState.Disabled);
            await Assert.That(selection.GetMembers(nameof(Autodesk.Revit.UI.Selection.Selection.PickPoint)).Select(static member => member.State)).All(static state => state == MemberState.Disabled);
            await Assert.That(selection.GetMembers(nameof(Autodesk.Revit.UI.Selection.Selection.PickElementsByRectangle)).Select(static member => member.State)).All(static state => state == MemberState.Disabled);
        }
    }

    private static DecomposedObject Decompose(object value)
    {
        return LookupComposer.Decompose(value, new DecomposeOptions<Document>
        {
            Context = UiApplication.ActiveUIDocument.Document,
            Descriptors = AddinDescriptors.Default,
            EnableExtensions = true,
            EnableRedirection = true,
            IncludeUnsupported = true
        });
    }
}
