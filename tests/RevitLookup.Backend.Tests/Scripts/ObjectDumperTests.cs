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

#if NET
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Scripts;
using RevitLookup.Backend.Tests.Inspection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Scripts;

internal sealed class ObjectDumperTests : IDisposable
{
    private const int MaxItemCount = 2;

    private readonly InspectionClient _client = new();
    private readonly ObjectDumper<SampleDocument> _dumper;

    public ObjectDumperTests()
    {
        SampleBuilding.AddTo(_client.Document);
        _dumper = new ObjectDumper<SampleDocument>(_client.Objects, _client.Services.GetRequiredService<MemberReader<SampleDocument>>(), _client.Model, _client.Model, _client.Services.GetRequiredService<ObjectPaths<SampleDocument>>(), MaxItemCount, maxTextLength: 10);
    }

    [After(Test)]
    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task Read_NoMemberPaths_ReturnsFirstMembersWithShortTexts()
    {
        // Act
        var output = _dumper.Read(_client.Document.Elements[101], []);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(output.Value).IsTypeOf<ObjectValue>();
            await Assert.That(output.MemberPaths).IsNull();
            await Assert.That(output.Objects).Count().IsEqualTo(1);
            await Assert.That(output.Objects[0].Path).IsEqualTo("101");
            await Assert.That(output.Objects[0].Members).Count().IsEqualTo(MaxItemCount);
            await Assert.That(output.Objects[0].MemberCount).IsGreaterThan(MaxItemCount);
            await Assert.That(output.Objects[0].Members.Select(static member => member.Value?.Text.Length ?? 0)).All(static length => length <= 10);
        }
    }

    [Test]
    public async Task Read_MemberPaths_ReturnsCompleteValuesInOrderOfPaths()
    {
        // Act
        var output = _dumper.Read(_client.Document.Elements[101], ["Name", "Id", "Layers"]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(output.MemberPaths!).IsEquivalentTo(["Name", "Id", "Layers"], CollectionOrdering.Matching);
            await Assert.That(output.Objects[0].Members.Select(static member => member.Value!.Text)).IsEquivalentTo([SampleBuilding.BrickTypeName, "101", "0 items"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Read_CollectionWithMemberPaths_ReturnsFirstItems()
    {
        // Act
        var output = _dumper.Read(_client.Document.Elements.Values, ["Id"]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(((CollectionValue)output.Value).ItemCount).IsEqualTo(_client.Document.Elements.Count);
            await Assert.That(output.Objects.Select(static target => target.Path!)).IsEquivalentTo(["20", "10"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Read_MemberOfSomeItems_FailsOnlyForOtherItems()
    {
        // Act
        var output = _dumper.Read(new[] { _client.Document.Elements[20], _client.Document.Elements[301] }, ["Elevation"]);

        // Assert
        await Assert.That(output.Objects.Select(static target => target.Members[0].State)).IsEquivalentTo([MemberState.Evaluated, MemberState.Failed], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Read_CollectionWithoutMemberPaths_ReturnsTextsOfFirstItems()
    {
        // Act
        var output = _dumper.Read(new[] { "W-1", "W-2", "W-3" }, []);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(output.Objects).IsEmpty();
            await Assert.That(((CollectionValue)output.Value).ItemCount).IsEqualTo(3);
            await Assert.That(((CollectionValue)output.Value).FirstItems).IsEquivalentTo(["W-1", "W-2"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Read_PointWithMemberPath_ReturnsItsMember()
    {
        // Act
        var output = _dumper.Read(new SamplePoint(1, 2, 3), ["Y"]);

        // Assert
        await Assert.That(output.Objects[0].Members[0].Value!.Text).IsEqualTo("2");
    }

    [Test]
    public async Task Read_Null_ReturnsNull()
    {
        // Act
        var output = _dumper.Read(value: null, []);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(output.Value).IsTypeOf<NullValue>();
            await Assert.That(output.Objects).IsEmpty();
        }
    }

    [Test]
    [Arguments("Missing")]
    [Arguments("Name.Missing")]
    public async Task Read_MissingMember_ThrowsArgumentException(string memberPath)
    {
        // Act
        var exception = await Assert.That(() => _dumper.Read(_client.Document.Elements.Values, [memberPath])).Throws<ArgumentException>();

        // Assert
        await Assert.That(exception!.Message).Contains("'Missing'");
    }

    [Test]
    public async Task Read_NumberWithMemberPath_ThrowsArgumentException()
    {
        await Assert.That(() => _dumper.Read(1, ["Name"])).Throws<ArgumentException>();
    }

    [Test]
    public async Task Read_AnyObject_OpensNoObjectForClient()
    {
        // Act
        _dumper.Read(_client.Document.Elements[101], []);
        _dumper.Read(_client.Document.Elements.Values, ["Id", "Document"]);

        // Assert
        await Assert.That(_client.Objects.Registry.Count).IsEqualTo(0);
    }
}
#endif
