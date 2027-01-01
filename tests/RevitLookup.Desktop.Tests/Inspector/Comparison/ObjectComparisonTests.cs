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

using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Comparison;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison;

internal sealed class ObjectComparisonTests
{
    [Test]
    public async Task Add_DifferentValues_CountsObjectsOfEachValue()
    {
        // Act
        var member = SampleSet.CreateValues(SampleSet.CreateNumber(1), SampleSet.CreateNumber(2), SampleSet.CreateNumber(1));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.IsDifferent).IsTrue();
            await Assert.That(member.Frequencies.Select(frequency => (frequency.Text!, frequency.ObjectCount))).IsEquivalentTo([("1", 2), ("2", 1)], CollectionOrdering.Matching);
            await Assert.That(Enumerable.Range(0, 3).Select(member.GetValueIndex)).IsEquivalentTo([0, 1, 0], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Add_NumbersWithErrorOfCalculation_AreEqual()
    {
        // Act
        var member = SampleSet.CreateValues(SampleSet.CreateNumber(0.3), SampleSet.CreateNumber(0.1 + 0.2));

        // Assert
        await Assert.That(member.IsDifferent).IsFalse();
    }

    [Test]
    public async Task Add_VectorsWithinToleranceOfRevit_AreEqual()
    {
        // Act
        var member = SampleSet.CreateValues(CreateVector(x: 1, y: 0), CreateVector(x: 1, y: -1e-10), CreateVector(x: 1, y: 1e-8));

        // Assert
        await Assert.That(member.Frequencies.Select(frequency => frequency.ObjectCount)).IsEquivalentTo([2, 1], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Add_NullAndEmptyText_AreDifferent()
    {
        // Act
        var member = SampleSet.CreateValues(new NullValue { Text = "null", Shape = NullShape.Object }, new TextValue { Text = string.Empty }, new TextValue { Text = "null" });

        // Assert
        await Assert.That(member.Frequencies).Count().IsEqualTo(3);
    }

    [Test]
    public async Task Add_ObjectWithOtherMembers_ContainsCommonMembers()
    {
        // Arrange
        var comparison = new ObjectComparison(objectCount: 2);
        var width = SampleSet.CreateMember("Width", SampleSet.CreateNumber(1));

        // Act
        comparison.Add(0, SampleSet.CreateObject(0), [SampleSet.CreateMember("CurtainGrid", new NullValue { Text = "null", Shape = NullShape.Object }), width]);
        var hadOtherMembers = comparison.HasOtherMembers;
        comparison.Add(1, SampleSet.CreateObject(1), [width, SampleSet.CreateMember("HandFlipped", new BooleanValue { Text = "true", Value = true })]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(hadOtherMembers).IsFalse();
            await Assert.That(comparison.HasOtherMembers).IsTrue();
            await Assert.That(comparison.Members.Select(member => member.Declaration.Name)).IsEquivalentTo(["Width"]);
        }
    }

    [Test]
    public async Task Add_ParameterOfDifferentClasses_IsOneMember()
    {
        // Arrange
        var comparison = new ObjectComparison(objectCount: 2);
        var parameter = SampleSet.CreateMember("Comments", new TextValue { Text = "Check" }) with { Kind = MemberKind.Parameter, BuiltInParameter = "ALL_MODEL_INSTANCE_COMMENTS" };

        // Act
        comparison.Add(0, SampleSet.CreateObject(0), [parameter]);
        comparison.Add(1, SampleSet.CreateObject(1, "Autodesk.Revit.DB.Floor"), [parameter with { DeclaringType = "Autodesk.Revit.DB.Floor" }]);

        // Assert
        await Assert.That(comparison.Members.Select(member => member.ObjectCount)).IsEquivalentTo([2]);
    }

    [Test]
    public async Task Add_FailedMembers_AreEqualIfExceptionIsEqual()
    {
        // Arrange
        var comparison = new ObjectComparison(objectCount: 3);
        var failedMember = SampleSet.CreateMember("HostParameter", SampleSet.CreateNumber(1)) with { State = MemberState.Failed, Value = null, Exception = new MemberExceptionInfo { Type = "System.InvalidOperationException", Message = "No host" } };

        // Act
        comparison.Add(0, SampleSet.CreateObject(0), [failedMember]);
        comparison.Add(1, SampleSet.CreateObject(1), [failedMember with { ComputationMilliseconds = 1 }]);
        comparison.Add(2, SampleSet.CreateObject(2), [failedMember with { Exception = failedMember.Exception with { Message = "Another host" } }]);

        // Assert
        await Assert.That(comparison.Members[0].Frequencies.Select(frequency => frequency.ObjectCount)).IsEquivalentTo([2, 1], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Find_UnreadObject_ReturnsNull()
    {
        // Arrange
        var comparison = new ObjectComparison(objectCount: 2);
        comparison.Add(1, SampleSet.CreateObject(1), [SampleSet.CreateMember("Width", SampleSet.CreateNumber(1))]);
        var key = comparison.Members[0].Key;

        // Assert
        await Assert.That(comparison.Find(0, key)).IsNull();
        await Assert.That(comparison.Find(1, key)?.Text).IsEqualTo("1");
    }

    [Test]
    public async Task CreateSubset_ObjectsOfOneValue_HasCommonValue()
    {
        // Arrange
        var comparison = SampleSet.Create(SampleSet.CreateNumber(1), SampleSet.CreateNumber(2), SampleSet.CreateNumber(1), SampleSet.CreateNumber(2));

        // Act
        var subset = comparison.CreateSubset([1, 3]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(subset.ReadCount).IsEqualTo(2);
            await Assert.That(subset.GetObject(1)).IsEqualTo(comparison.GetObject(3));
            await Assert.That(subset.Members[0].Frequencies.Select(frequency => (frequency.Text!, frequency.ObjectCount))).IsEquivalentTo([("2", 2)]);
        }
    }

    [Test]
    public async Task CreateSubset_CommonValue_CountsObjectsOfSubset()
    {
        // Arrange
        var comparison = SampleSet.Create(SampleSet.CreateNumber(1), SampleSet.CreateNumber(1), SampleSet.CreateNumber(1));

        // Act
        var subset = comparison.CreateSubset([0, 2]);

        // Assert
        await Assert.That(subset.Members[0].Frequencies.Select(frequency => frequency.ObjectCount)).IsEquivalentTo([2]);
    }

    [Test]
    [Arguments("Autodesk.Revit.DB.Wall", true)]
    [Arguments("Autodesk.Revit.DB.Floor", false)]
    public async Task FindCommonObject_ClassOfSecondObject_DeterminesResult(string type, bool isFound)
    {
        // Arrange
        var comparison = new ObjectComparison(objectCount: 3);
        comparison.Add(0, SampleSet.CreateObject(0), []);
        comparison.Add(1, SampleSet.CreateObject(1, type), []);

        // Act
        var commonObject = comparison.FindCommonObject();

        // Assert
        await Assert.That(commonObject is not null).IsEqualTo(isFound);
    }

    private static VectorValue CreateVector(double x, double y)
    {
        return new VectorValue { Text = $"{x}, {y}, 0", X = x, Y = y, Z = 0 };
    }
}
