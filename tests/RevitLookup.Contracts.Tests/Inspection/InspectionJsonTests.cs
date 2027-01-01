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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Contracts.Tests.Inspection;

internal sealed class InspectionJsonTests
{
    [Test]
    [MethodDataSource(nameof(GetValues))]
    public async Task FormatObject_Value_ReturnsJson(InspectedValue value, string expectedJson)
    {
        // Act
        var json = Format(CreateMember() with { State = MemberState.Evaluated, Value = value });

        // Assert
        await Assert.That(json).IsEqualTo($$"""{ "Value": {{expectedJson}} }""");
        using var document = JsonDocument.Parse(json);
    }

    [Test]
    public async Task FormatObject_Exception_ReturnsTypeAndMessage()
    {
        // Act
        var json = Format(CreateMember() with { State = MemberState.Failed, Exception = new MemberExceptionInfo { Type = "System.ArgumentException", Message = "The \"index\" is\nwrong" } });

        // Assert
        await Assert.That(json).IsEqualTo("""{ "Value": { "exception": { "type": "System.ArgumentException", "message": "The \"index\" is\nwrong" } } }""");
    }

    [Test]
    public async Task FormatObject_DeferredMember_ReturnsNull()
    {
        await Assert.That(Format(CreateMember() with { State = MemberState.Deferred })).IsEqualTo("""{ "Value": null }""");
    }

    [Test]
    [Arguments("Rules", 16, """{ "$path": "Rules", "$itemCount": 16, "Value": null }""")]
    [Arguments("850211", null, """{ "$path": "850211", "Value": null }""")]
    [Arguments(null, null, """{ "Value": null }""")]
    public async Task FormatObject_PathAndItemCount_PrecedeMembers(string? path, int? itemCount, string expectedJson)
    {
        await Assert.That(InspectionJson.FormatObject(path, itemCount, exception: null, [("Value", CreateMember())])).IsEqualTo(expectedJson);
    }

    [Test]
    public async Task FormatObject_Exception_ReplacesMembers()
    {
        // Arrange
        var exception = new MemberExceptionInfo { Type = "Autodesk.Revit.Exceptions.ArgumentException", Message = "The \"Tee\" isn't a segment." };

        // Act
        var json = InspectionJson.FormatObject("42.GetSegmentLength()[1]", itemCount: null, exception, [("Value", CreateMember())]);

        // Assert
        await Assert.That(json).IsEqualTo("""{ "$path": "42.GetSegmentLength()[1]", "$exception": { "type": "Autodesk.Revit.Exceptions.ArgumentException", "message": "The \"Tee\" isn't a segment." } }""");
    }

    [Test]
    public async Task FormatArray_Objects_ReturnsOneLineForEachObject()
    {
        // Act
        var emptyJson = InspectionJson.FormatArray([]);
        var json = InspectionJson.FormatArray(["{ }", "null"]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(emptyJson).IsEqualTo("[]");
            await Assert.That(json).IsEqualTo($"[{Environment.NewLine}    {{ }},{Environment.NewLine}    null{Environment.NewLine}]");
        }
    }

    private static string Format(InspectedMember member)
    {
        return InspectionJson.FormatObject(path: null, itemCount: null, exception: null, [(member.Name, member)]);
    }

    public static IEnumerable<Func<(InspectedValue Value, string ExpectedJson)>> GetValues()
    {
        yield return static () => (new NullValue { Shape = NullShape.Object, Text = "null" }, "null");
        yield return static () => (new BooleanValue { Value = true, Text = "true" }, "true");
        yield return static () => (new NumberValue { Value = 16.404199475065617, Text = "16.4" }, "16.404199475065617");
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
