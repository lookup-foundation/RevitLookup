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

using Autodesk.Revit.DB;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Inspection;

namespace RevitLookup.Playground.Tests.Revit.Inspection;

internal sealed class EmulatedArgumentsTests : IDisposable
{
    private readonly EmulatedAddin _addin = new(EmulatedAddin.RevitVersions[^1], ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);
    private readonly EmulatedArguments _arguments = new();

    public void Dispose()
    {
        _addin.Dispose();
    }

    [Test]
    [Arguments(typeof(ElementId), ArgumentKind.ElementId, "-1", "Level 1")]
    [Arguments(typeof(Wall), ArgumentKind.ElementId, "875211", "525211")]
    [Arguments(typeof(Category), ArgumentKind.CategoryId, "-2000011", "Walls")]
    [Arguments(typeof(XYZ), ArgumentKind.Vector, "0, 0.5, 1", "0, 1")]
    [Arguments(typeof(UV), ArgumentKind.Uv, "0, 1", "0")]
    public async Task ParseArgument_TextOfKind_ReturnsOnlyValueOfType(Type type, ArgumentKind expectedKind, string text, string wrongText)
    {
        // Arrange
        var document = _addin.Revit.Session.ActiveDocument!.Object;

        // Act
        var kind = _arguments.GetArgumentKind(type);
        var value = _arguments.ParseArgument(text, type, document);
        var wrongValue = _arguments.ParseArgument(wrongText, type, document);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(kind).IsEqualTo(expectedKind);
            await Assert.That(value?.GetType()).IsEqualTo(type);
            await Assert.That(wrongValue).IsNull();
        }
    }
}
