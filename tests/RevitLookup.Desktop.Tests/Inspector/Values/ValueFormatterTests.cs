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

using System.Windows.Input;
using Avalonia.Media;
using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Values;
using ColorValue = LookupFoundation.UI.Avalonia.Inspection.ColorValue;
using NullValue = LookupFoundation.UI.Avalonia.Inspection.NullValue;
using QuantityValue = LookupFoundation.UI.Avalonia.Inspection.QuantityValue;
using TextValue = LookupFoundation.UI.Avalonia.Inspection.TextValue;
using VectorValue = LookupFoundation.UI.Avalonia.Inspection.VectorValue;

namespace RevitLookup.Desktop.Tests.Inspector.Values;

internal sealed class ValueFormatterTests
{
    private static readonly ICommand OpenCommand = new RelayCommand(static () => { });

    [Test]
    [MethodDataSource(nameof(GetValues))]
    public async Task Format_EvaluatedMember_ReturnsViewOfValueKind(InspectedValue value, FormattedValue expectedValue)
    {
        // Act
        var formattedValue = ValueFormatter.Format(new MemberContent(CreateMember(MemberState.Evaluated) with { Value = value }, OpenCommand, DecimalDigitCount: null));

        // Assert
        await Assert.That(formattedValue).IsEqualTo(expectedValue);
    }

    [Test]
    [Arguments(MemberState.Deferred, "Not evaluated")]
    [Arguments(MemberState.ArgumentsRequired, "Not evaluated")]
    [Arguments(MemberState.Disabled, "Disabled")]
    public async Task Format_MemberWithoutValue_ReturnsStateWithReason(MemberState state, string expectedText)
    {
        // Act
        var formattedValue = (StateValue)ValueFormatter.Format(new MemberContent(CreateMember(state), OpenCommand, DecimalDigitCount: null));

        // Assert
        await Assert.That(formattedValue.State).IsEqualTo(expectedText);
        await Assert.That(formattedValue.Reason).IsNotNull();
    }

    [Test]
    public async Task Format_FailedMember_ReturnsTypeAndMessageOfException()
    {
        // Arrange
        var exception = new MemberException { Type = "Autodesk.Revit.Exceptions.InvalidOperationException", Message = "The wall is not stacked." };

        // Act
        var formattedValue = ValueFormatter.Format(new MemberContent(CreateMember(MemberState.Failed) with { Exception = exception }, OpenCommand, DecimalDigitCount: null));

        // Assert
        await Assert.That(formattedValue).IsEqualTo(new ErrorValue("InvalidOperationException", "The wall is not stacked."));
    }

    public static IEnumerable<Func<(InspectedValue Value, FormattedValue ExpectedValue)>> GetValues()
    {
        yield return () => (new Contracts.Inspection.Values.NullValue { Shape = NullShape.Object, Text = "null" }, new NullValue());
        yield return () => (new Contracts.Inspection.Values.NullValue { Shape = NullShape.Text, Text = "null" }, new NullValue(NullValueKind.Text));
        yield return () => (new Contracts.Inspection.Values.NullValue { Shape = NullShape.Color, Text = "null" }, new NullValue(NullValueKind.Color));
        yield return () => (new Contracts.Inspection.Values.TextValue { Text = "" }, new TextValue(""));
        yield return () => (new Contracts.Inspection.Values.TextValue { Text = "Snow", Length = 1_200 }, new TextValue("Snow…"));
        yield return () => (new BooleanValue { Value = false, Text = "false" }, new FlagValue(false));
        yield return () => (new NumberValue { Value = 0.41, Text = "0.41" }, new TextValue("0.41"));
        yield return () => (new Contracts.Inspection.Values.QuantityValue { Value = 125, Unit = "mm", InternalValue = 0.41, Text = "125 mm" }, new QuantityValue("125", "mm"));
        yield return () => (new Contracts.Inspection.Values.QuantityValue { Value = 1.5, Unit = "ft", InternalValue = 1.5, Text = "1' 6\"" }, new TextValue("1' 6\""));
        yield return () => (new Contracts.Inspection.Values.VectorValue { X = 0, Y = -1, Z = 0, Text = "0, -1, 0" }, new VectorValue("0", "-1", "0"));
        yield return () => (new Contracts.Inspection.Values.ColorValue { Hex = "#AA5C46", Text = "170, 92, 70" }, new ColorValue(Color.FromRgb(170, 92, 70)));
        yield return () => (new EnumValue { Name = "NonBearing", Text = "NonBearing" }, new TextValue("NonBearing"));
        yield return () => (new FileValue { Path = @"C:\Models\Tower.rvt", Text = @"C:\Models\Tower.rvt" }, new PathValue(@"C:\Models\Tower.rvt"));
        yield return () => (new ForgeTypeIdValue { Id = "autodesk.unit.unit:millimeters-1.0.1", Label = "Millimeters", Text = "Millimeters" }, new LabelValue { Label = "Millimeters", Id = "autodesk.unit.unit:millimeters-1.0.1" });
        yield return () => (new InvalidElementIdValue { Text = "-1" }, new AbsentValue { Name = "no element", Detail = "ElementId.InvalidElementId (-1)" });
        yield return () => (new ImageValue { ObjectId = "o:3", WidthPixels = 64, HeightPixels = 32, Text = "64 × 32" }, new PictureValue { Width = 64, Height = 32 });
        yield return () => (new ObjectValue { ObjectId = "o:1", Text = "Level 1, ID311" }, new LinkValue("Level 1, ID311", Detail: null, OpenCommand));
        yield return () => (new CollectionValue { ObjectId = "o:2", ItemCount = 0, FirstItems = [], Text = "0 items" }, new AbsentValue { Name = "0 items" });
        yield return () => (new CollectionValue { ObjectId = "o:2", ItemCount = 2, FirstItems = ["Comments", "Mark"], Text = "2 items" }, new LinkValue("2 items", "Comments, Mark", OpenCommand));
        yield return () => (new UnknownValue { Text = "Snow" }, new TextValue("Snow"));
    }

    private static InspectedMember CreateMember(MemberState state)
    {
        return new InspectedMember
        {
            Kind = MemberKind.Property,
            Name = "Mark",
            DeclaringType = "Autodesk.Revit.DB.Element",
            ReturnType = "System.String",
            CanWrite = false,
            State = state
        };
    }
}
