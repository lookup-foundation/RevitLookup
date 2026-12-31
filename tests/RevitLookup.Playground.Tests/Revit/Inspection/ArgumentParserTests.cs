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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Playground.Revit;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Tests.Revit.Inspection;

internal sealed class ArgumentParserTests : IDisposable
{
    private const string NumberError = "Enter a number, for example 3.28.";
    private const string ElementIdError = "Enter the ID of an element.";
    private const string PointError = "Enter three numbers with commas between them, for example 0, 0, 1.";

    private readonly EmulatedAddin _addin = new(EmulatedAddin.RevitVersions[^1], ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);
    private readonly ArgumentParser<Document> _parser;

    public ArgumentParserTests()
    {
        _parser = _addin.Services.GetRequiredService<ArgumentParser<Document>>();
    }

    public void Dispose()
    {
        _addin.Dispose();
    }

    [Test]
    [Arguments(typeof(string), ArgumentKind.Text)]
    [Arguments(typeof(char), ArgumentKind.Text)]
    [Arguments(typeof(bool), ArgumentKind.Boolean)]
    [Arguments(typeof(int?), ArgumentKind.Number)]
    [Arguments(typeof(decimal), ArgumentKind.Number)]
    [Arguments(typeof(DateTime), ArgumentKind.Date)]
    [Arguments(typeof(Guid), ArgumentKind.Guid)]
    [Arguments(typeof(AttachmentLocation), ArgumentKind.Enum)]
    [Arguments(typeof(AttachmentLocation[]), ArgumentKind.Enum)]
    [Arguments(typeof(ElementId), ArgumentKind.ElementId)]
    [Arguments(typeof(ISet<ElementId>), ArgumentKind.ElementId)]
    [Arguments(typeof(View), ArgumentKind.ElementId)]
    [Arguments(typeof(Category), ArgumentKind.CategoryId)]
    [Arguments(typeof(Document), ArgumentKind.Document)]
    [Arguments(typeof(ForgeTypeId), ArgumentKind.ForgeTypeId)]
    [Arguments(typeof(XYZ), ArgumentKind.Vector)]
    [Arguments(typeof(IList<XYZ>), ArgumentKind.Vector)]
    [Arguments(typeof(UV), ArgumentKind.Uv)]
    [Arguments(typeof(Curve), ArgumentKind.Unsupported)]
    [Arguments(typeof(object), ArgumentKind.Unsupported)]
    [Arguments(typeof(IList<Document>), ArgumentKind.Unsupported)]
    public async Task GetKind_Type_StatesTextOfValue(Type type, ArgumentKind expectedKind)
    {
        await Assert.That(_parser.GetKind(type)).IsEqualTo(expectedKind);
    }

    [Test]
    [Arguments(typeof(string), "", null)]
    [Arguments(typeof(int), "1", null)]
    [Arguments(typeof(int), "1.5", "Enter a whole number from -2147483648 to 2147483647.")]
    [Arguments(typeof(int), "", "Enter a whole number from -2147483648 to 2147483647.")]
    [Arguments(typeof(byte), "256", "Enter a whole number from 0 to 255.")]
    [Arguments(typeof(double), "3.28", null)]
    [Arguments(typeof(double), "3,28", NumberError)]
    [Arguments(typeof(double), "10'", NumberError)]
    [Arguments(typeof(decimal), "3,28", NumberError)]
    [Arguments(typeof(uint), "4294967295", null)]
    [Arguments(typeof(uint), "-1", "Enter a whole number from 0 to 4294967295.")]
    [Arguments(typeof(long), "9223372036854775808", "Enter a whole number from -9223372036854775808 to 9223372036854775807.")]
    [Arguments(typeof(char), "ab", "Enter one character.")]
    [Arguments(typeof(bool), "yes", "Enter true or false.")]
    [Arguments(typeof(DateTime), "2027-01-31", null)]
    [Arguments(typeof(DateTime), "asd", "Enter a date, for example 2027-01-31.")]
    [Arguments(typeof(int?), "null", null)]
    [Arguments(typeof(int?), "asd", "Enter a whole number from -2147483648 to 2147483647.")]
    [Arguments(typeof(Guid), "4f1b", "Enter a GUID.")]
    [Arguments(typeof(AttachmentLocation), "Middle", "Enter the name of a value of AttachmentLocation.")]
    [Arguments(typeof(AttachmentLocation[]), "Top, Base", null)]
    [Arguments(typeof(AttachmentLocation[]), "Top, Middle", "Enter the names of the values of AttachmentLocation with commas between them.")]
    [Arguments(typeof(ElementId), "-1", null)]
    [Arguments(typeof(ElementId), "Level 1", ElementIdError)]
    [Arguments(typeof(ElementId), "null", null)]
    [Arguments(typeof(XYZ), "0, 0.5, 1", null)]
    [Arguments(typeof(XYZ), "0, 1", PointError)]
    [Arguments(typeof(UV), "0, 1", null)]
    [Arguments(typeof(UV), "0", "Enter two numbers with a comma between them, for example 0.5, 0.5.")]
    [Arguments(typeof(Wall), "875211", null)]
    [Arguments(typeof(View), "", ElementIdError)]
    [Arguments(typeof(View), "875211", "The document doesn't contain an object of the class View with the ID 875211.")]
    [Arguments(typeof(IList<View>), "875211", "The document doesn't contain an object of the class View with the ID 875211.")]
    [Arguments(typeof(Category), "-2000011", null)]
    [Arguments(typeof(Category), "", "Enter the ID of a category.")]
    [Arguments(typeof(Category), "Walls", "The document doesn't contain an object of the class Category with the ID Walls.")]
    [Arguments(typeof(Document), "", null)]
    [Arguments(typeof(Document), "d:9", "Revit closed the document. Select another one.")]
    [Arguments(typeof(ISet<ElementId>), "1001, 1002", null)]
    [Arguments(typeof(ISet<ElementId>), "", null)]
    [Arguments(typeof(ISet<ElementId>), "null", null)]
    [Arguments(typeof(ISet<ElementId>), "1001, Level 1", ElementIdError)]
    [Arguments(typeof(IList<XYZ>), "(0, 0, 1), (1, 0, 0)", null)]
    [Arguments(typeof(IList<XYZ>), "(0, 0, 1), (1, 0)", PointError)]
    [Arguments(typeof(IList<bool>), "true, no", "Enter true or false.")]
    [Arguments(typeof(Curve), "1", "Only a C# script can pass an argument of the type Curve.")]
    public async Task TryParse_Text_RequiresNotationOfType(Type type, string text, string? expectedError)
    {
        // Arrange
        var document = _addin.Revit.Session.ActiveDocument!.Object;

        // Act
        var error = _addin.Revit.Run(() => _parser.TryParse(text, type, document, out _) ? null : _parser.DescribeError(text, type, document));

        // Assert
        await Assert.That(error).IsEqualTo(expectedError);
    }

    [Test]
    public async Task TryParse_ObjectWithoutDocument_RequiresOpenDocument()
    {
        // Act
        var isParsed = _parser.TryParse(string.Empty, typeof(Document), document: null, out _);
        var error = _parser.DescribeError(string.Empty, typeof(Document), document: null);

        // Assert
        await Assert.That((isParsed, error)).IsEqualTo((false, "The object belongs to no document. Select one of the open documents."));
    }

    [Test]
    public async Task TryParse_UniqueId_ReturnsElement()
    {
        // Arrange
        var wall = _addin.Revit.Session.ActiveDocument!.Walls[0];

        // Act
        var element = _addin.Revit.Run(() => _parser.TryParse(wall.UniqueId, typeof(Element), wall.Document.Object, out var value) ? value : null);

        // Assert
        await Assert.That(element).IsEqualTo(wall.Object);
    }
}
