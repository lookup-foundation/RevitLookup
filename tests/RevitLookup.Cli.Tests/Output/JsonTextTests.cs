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

using System.Text.Json;
using RevitLookup.Cli.Output;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Cli.Tests.Output;

internal sealed class JsonTextTests
{
    [Test]
    [MethodDataSource(nameof(GetValues))]
    public async Task FormatMember_Value_ReturnsJson(InspectedValue value, string expectedJson)
    {
        // Act
        var json = JsonText.FormatMember(CreateMember() with { State = MemberState.Evaluated, Value = value });

        // Assert
        await Assert.That(json).IsEqualTo(expectedJson);
        using var document = JsonDocument.Parse(json);
    }

    [Test]
    public async Task FormatMember_Exception_ReturnsTypeAndMessage()
    {
        // Act
        var json = JsonText.FormatMember(CreateMember() with { State = MemberState.Failed, Exception = new MemberException { Type = "System.ArgumentException", Message = "The \"index\" is\nwrong" } });

        // Assert
        await Assert.That(json).IsEqualTo("""{ "exception": { "type": "System.ArgumentException", "message": "The \"index\" is\nwrong" } }""");
    }

    [Test]
    public async Task FormatMember_DeferredMember_ReturnsNull()
    {
        await Assert.That(JsonText.FormatMember(CreateMember() with { State = MemberState.Deferred })).IsEqualTo("null");
    }

    public static IEnumerable<Func<(InspectedValue Value, string ExpectedJson)>> GetValues()
    {
        yield return static () => (new NullValue { Shape = NullShape.Object, Text = "null" }, "null");
        yield return static () => (new BooleanValue { Value = true, Text = "true" }, "true");
        yield return static () => (new NumberValue { Value = 0.9514435695538058, Text = "0.95" }, "0.9514435695538058");
        yield return static () => (new NumberValue { Value = double.NaN, Text = "NaN" }, "\"NaN\"");
        yield return static () => (new QuantityValue { Value = 5000, Unit = "mm", InternalValue = 16.404199475065617, Text = "5000 mm" }, """{ "internalValue": 16.404199475065617, "text": "5000 mm" }""");
        yield return static () => (new VectorValue { X = 1, Y = -0.5, Z = 0, Text = "1, -0.5, 0" }, """{ "x": 1, "y": -0.5, "z": 0 }""");
        yield return static () => (new CollectionValue { ObjectId = "o:1", ItemCount = 3, FirstItems = ["Brick", "Größe"], Text = "3 items" }, """{ "itemCount": 3, "firstItems": ["Brick", "Größe"] }""");
        yield return static () => (new TextValue { Text = "C:\\Models" }, """
            "C:\\Models"
            """);
        yield return static () => (new EnumValue { Name = "Bearing", Text = "Bearing" }, "\"Bearing\"");
    }

    private static InspectedMember CreateMember()
    {
        return new InspectedMember
        {
            Kind = MemberKind.Property,
            Name = "Value",
            DeclaringType = "System.Object",
            ReturnType = "System.Object",
            CanWrite = false,
            State = MemberState.Pending
        };
    }
}
