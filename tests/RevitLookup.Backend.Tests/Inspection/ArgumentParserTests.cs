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

using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Backend.Tests.Inspection;

internal sealed class ArgumentParserTests
{
    private const string NumberError = "Enter a number, for example 3.28.";
    private const string PointError = "Enter three numbers with commas between them, for example 0, 0, 1.";

    private readonly FakeRevitModel _model = new();
    private readonly ArgumentParser<SampleDocument> _parser;

    public ArgumentParserTests()
    {
        _parser = new ArgumentParser<SampleDocument>(_model, _model);
    }

    [Test]
    [Arguments(typeof(string), ArgumentKind.Text)]
    [Arguments(typeof(char), ArgumentKind.Text)]
    [Arguments(typeof(bool), ArgumentKind.Boolean)]
    [Arguments(typeof(int?), ArgumentKind.Number)]
    [Arguments(typeof(decimal), ArgumentKind.Number)]
    [Arguments(typeof(DateTime), ArgumentKind.Date)]
    [Arguments(typeof(Guid), ArgumentKind.Guid)]
    [Arguments(typeof(DayOfWeek[]), ArgumentKind.Enum)]
    [Arguments(typeof(ISet<SampleElement>), ArgumentKind.ElementId)]
    [Arguments(typeof(SampleDocument), ArgumentKind.Document)]
    [Arguments(typeof(IList<SampleDocument>), ArgumentKind.Unsupported)]
    [Arguments(typeof(object), ArgumentKind.Unsupported)]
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
    [Arguments(typeof(decimal), "3,28", NumberError)]
    [Arguments(typeof(uint), "4294967295", null)]
    [Arguments(typeof(long), "9223372036854775808", "Enter a whole number from -9223372036854775808 to 9223372036854775807.")]
    [Arguments(typeof(char), "ab", "Enter one character.")]
    [Arguments(typeof(bool), "yes", "Enter true or false.")]
    [Arguments(typeof(DateTime), "2027-01-31", null)]
    [Arguments(typeof(DateTime), "asd", "Enter a date, for example 2027-01-31.")]
    [Arguments(typeof(int?), "null", null)]
    [Arguments(typeof(int?), "asd", "Enter a whole number from -2147483648 to 2147483647.")]
    [Arguments(typeof(Guid), "4f1b", "Enter a GUID.")]
    [Arguments(typeof(SampleElement), "", "Enter the ID of an element.")]
    [Arguments(typeof(SampleElement), "null", null)]
    [Arguments(typeof(SamplePoint), "0, 0.5, 1", null)]
    [Arguments(typeof(SamplePoint), "0, 1", PointError)]
    [Arguments(typeof(IList<SamplePoint>), "(0, 0, 1), (1, 0, 0)", null)]
    [Arguments(typeof(IList<SamplePoint>), "(0, 0, 1), (1, 0)", PointError)]
    [Arguments(typeof(IList<bool>), "true, no", "Enter true or false.")]
    [Arguments(typeof(ISet<SampleElement>), "", null)]
    [Arguments(typeof(SampleDocument), "", "The object belongs to no document. Select one of the open documents.")]
    [Arguments(typeof(Version), "1", "Only a C# script can pass an argument of the type Version.")]
    public async Task TryParse_Text_RequiresNotationOfType(Type type, string text, string? expectedError)
    {
        // Act
        var error = _parser.TryParse(text, type, document: null, out _) ? null : _parser.DescribeError(text, type, document: null);

        // Assert
        await Assert.That(error).IsEqualTo(expectedError);
    }
}
