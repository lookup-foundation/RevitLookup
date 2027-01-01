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
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Editing;

namespace RevitLookup.Desktop.Tests.Inspector.Editing;

internal sealed class EditedMemberExtensionsTests
{
    public static IEnumerable<(InspectedMember Member, string? ExpectedText)> GetTexts()
    {
        yield return (CreateMember("System.String", new TextValue { Text = "Demolish" }), "Demolish");
        yield return (CreateMember("System.String", new NullValue { Text = "null", Shape = NullShape.Text }), string.Empty);
        yield return (CreateMember("System.Boolean", new BooleanValue { Text = "true", Value = true }), "true");
        yield return (CreateMember("System.Double", new NumberValue { Text = "0.3333333333333333", Value = 1d / 3 }), "0.3333333333333333");
        yield return (CreateMember("Autodesk.Revit.DB.WallFunction", new EnumValue { Text = "Exterior (1)", Name = "Exterior" }), "Exterior");
        yield return (CreateMember("Autodesk.Revit.DB.WallType", new ObjectValue { Text = "Interior - Partition, ID6515", ObjectId = "o:1" }), "6515");
        yield return (CreateMember("Autodesk.Revit.DB.ElementId", new ObjectValue { Text = "Solid, 100%", ObjectId = "o:1" }), null);
    }

    [Test]
    [MethodDataSource(nameof(GetTexts))]
    public async Task EditedText_Value_WritesSameValueAgain(InspectedMember member, string? expectedText)
    {
        await Assert.That(member.EditedText).IsEqualTo(expectedText);
        await Assert.That(member.HasEditedText).IsTrue();
    }

    [Test]
    public async Task HasEditedText_ObjectWithoutId_ReturnsFalse()
    {
        var member = CreateMember("Autodesk.Revit.DB.BoundingBoxXYZ", new ObjectValue { Text = "BoundingBoxXYZ", ObjectId = "o:1" });

        await Assert.That(member.HasEditedText).IsFalse();
    }

    [Test]
    public async Task HasEditedText_ReadOnlyOrFailedMember_ReturnsFalse()
    {
        var member = CreateMember("System.String", new TextValue { Text = "Demolish" });

        await Assert.That((member with { CanWrite = false }).HasEditedText).IsFalse();
        await Assert.That((member with { State = MemberState.Failed, Value = null }).HasEditedText).IsFalse();
    }

    [Test]
    [Arguments("Exterior", true)]
    [Arguments("Exterior, Interior", false)]
    public async Task EditedOptions_Enumeration_ContainsNamesOnlyForOneName(string name, bool hasOptions)
    {
        var member = CreateMember("Autodesk.Revit.DB.WallFunction", new EnumValue { Text = name, Name = name }) with { Options = ["Interior", "Exterior"] };

        await Assert.That(member.EditedOptions is not null).IsEqualTo(hasOptions);
    }

    [Test]
    [Arguments(QuantityUnitSystem.Imperial, "3000 mm", "2700", "2700 mm")]
    [Arguments(QuantityUnitSystem.Imperial, "9' - 10\"", "10", "10'")]
    [Arguments(QuantityUnitSystem.Imperial, "9' - 10\"", "3000 mm", "3000 mm")]
    [Arguments(QuantityUnitSystem.Project, "3000 mm", "2700", "2700")]
    public async Task AddUnit_TextOfPerson_AddsUnitOfWindow(QuantityUnitSystem unitSystem, string shownText, string text, string expectedText)
    {
        var member = CreateMember("System.Double", new QuantityValue { Text = shownText, Value = 1, Unit = shownText.EndsWith("mm", StringComparison.Ordinal) ? "mm" : "Feet and fractional inches", InternalValue = 1 });

        await Assert.That(member.AddUnit(text, unitSystem)).IsEqualTo(expectedText);
    }

    private static InspectedMember CreateMember(string returnType, InspectedValue value)
    {
        return new InspectedMember { Kind = MemberKind.Property, Name = "Value", DeclaringType = "Autodesk.Revit.DB.Wall", ReturnType = returnType, CanWrite = true, State = MemberState.Evaluated, Value = value };
    }
}
