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

using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection.Objects;

internal sealed class OpenObjectTests : IDisposable
{
    private readonly InspectionClient _client = new();

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    [Arguments("Partition", "Partition")]
    [Arguments("", "SampleWall")]
    public async Task Open_Element_DescribesIt(string name, string expectedName, CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWall { Id = 42, Name = name });

        // Act
        var description = await _client.OpenAsync("42", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(description.Path).IsEqualTo("42");
            await Assert.That(description.Name).IsEqualTo(expectedName);
            await Assert.That(description.Description).IsEqualTo("42");
            await Assert.That(description.Type).IsEqualTo(typeof(SampleWall).FullName);
            await Assert.That(description.BaseTypes).IsEquivalentTo([typeof(SampleElement).FullName!]);
            await Assert.That(description.Element).IsEqualTo(new ElementReference { DocumentId = "d:1", ElementId = 42 });
        }
    }

    [Test]
    public async Task RunAsync_WaitingRequest_CallsNoFunctionOutsideRevitThread(CancellationToken cancellationToken)
    {
        // Arrange
        var isCalled = false;

        // Act
        var request = _client.Objects.RunAsync<string>(_ =>
        {
            isCalled = true;

            return ["Wall"];
        }, cancellationToken);

        var isCalledBefore = isCalled;
        var result = await _client.CompleteAsync(request);

        // Assert
        await Assert.That(result).IsEqualTo("Wall");
        await Assert.That(isCalledBefore).IsFalse();
    }

    [Test]
    [Arguments("42.WallType", "7")]
    [Arguments("42.WallType.Layers", "7.Layers")]
    [Arguments("42.WallType.Layers[1]", "7.Layers[1]")]
    [Arguments("Document", "Document")]
    public async Task Open_NestedPath_ReturnsTheShortestPath(string path, string expectedPath, CancellationToken cancellationToken)
    {
        // Arrange
        var wallType = _client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.4), new SampleLayer("Air", 0.2) } });
        _client.Document.Add(new SampleWall { Id = 42, WallType = wallType });

        // Act
        var description = await _client.OpenAsync(path, cancellationToken);
        var repeatedDescription = await _client.OpenAsync(description.Path, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(description.Path).IsEqualTo(expectedPath);
            await Assert.That(repeatedDescription.Type).IsEqualTo(description.Type);
        }
    }

    [Test]
    [Arguments("UnitTypeId.Millimeters", "UnitTypeId.Millimeters")]
    [Arguments("SpecTypeId.Boolean.YesNo", "7")]
    [Arguments("SpecTypeId.Boolean.YesNo.Layers[0]", "7.Layers[0]")]
    public async Task Open_Identifier_FindsItsObject(string path, string expectedPath, CancellationToken cancellationToken)
    {
        // Arrange
        _client.Identifiers.Objects.Add("UnitTypeId.Millimeters", new SampleLayer("Brick", 0.4));
        _client.Identifiers.Objects.Add("SpecTypeId.Boolean.YesNo", _client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Air", 0.2) } }));

        // Act
        var description = await _client.OpenAsync(path, cancellationToken);

        // Assert
        await Assert.That(description.Path).IsEqualTo(expectedPath);
    }

    [Test]
    [Arguments("100", "100")]
    [Arguments("42.Color", "Color")]
    [Arguments("42.WallType.Name", "WallType")]
    [Arguments("42.Demolish()", "Demolish")]
    [Arguments("42.Material", "Material")]
    [Arguments("Document.Elements[3]", "[3]")]
    [Arguments("BuiltInCategory.OST_Walls", "BuiltInCategory")]
    [Arguments("42..Name", "42..Name")]
    public async Task Open_WrongPath_NamesTheMissingPart(string path, string expectedPart, CancellationToken cancellationToken)
    {
        // Arrange
        var wall = _client.Document.Add(new SampleWall { Id = 42 });

        // Act
        var exception = await Assert.That(async () => await _client.OpenAsync(path, cancellationToken)).Throws<ContractException>();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = expectedPart });
            await Assert.That(wall.DemolishCount).IsEqualTo(0);
            await Assert.That(_client.Objects.Registry.Count).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Open_Selection_OpensSelectedObjectsByTheirPaths(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWall { Id = 42, Name = "Partition" });
        var layer = new SampleLayer("Brick", 0.4);
        _client.Selection.Current = new SelectedReferences<SampleDocument>(_client.Document, [42L, layer, 999L]);

        // Act
        var selection = await _client.OpenAsync("Selection", cancellationToken);
        var items = await _client.SendAsync(inspection => inspection.GetItemsAsync(new GetItemsRequest { ObjectId = selection.ObjectId }, cancellationToken));
        var result = await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = items.ObjectIds }, cancellationToken));
        var name = await _client.OpenAsync("Selection[0].Name", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((selection.Path, selection.ItemCount)).IsEqualTo(("Selection", 2));
            await Assert.That(result.Objects.Select(static item => item.Path)).IsEquivalentTo(["42", "Selection[1]"], CollectionOrdering.Matching);
            await Assert.That(name.Name).IsEqualTo("Partition");
        }
    }

    [Test]
    public async Task Open_SelectionOfOtherDocument_IsEmpty(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWall { Id = 42 });
        _client.Model.OpenDocument("d:2");
        _client.Selection.Current = new SelectedReferences<SampleDocument>(_client.Document, [42L]);

        // Act
        var selection = await _client.OpenAsync("Selection", cancellationToken, "d:2");

        // Assert
        await Assert.That(selection.ItemCount).IsEqualTo(0);
    }

    [Test]
    public async Task Open_PathInAnotherDocument_ReadsItsElement(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWall { Id = 42, Name = "Active" });
        _client.Model.OpenDocument("d:2").Add(new SampleWall { Id = 42, Name = "Inactive" });

        // Act
        var description = await _client.OpenAsync("42", cancellationToken, "d:2");
        var exception = await Assert.That(async () => await _client.OpenAsync("42", cancellationToken, "d:3")).Throws<ContractException>();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(description.Name).IsEqualTo("Inactive");
            await Assert.That(exception!.Error).IsEqualTo(new DocumentClosedError());
        }
    }

    [Test]
    public async Task GetItems_Collection_OpensEachItem(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.4), new SampleLayer("Air", 0.2) } });
        var layers = await _client.OpenAsync("7.Layers", cancellationToken);

        // Act
        var items = await _client.SendAsync(inspection => inspection.GetItemsAsync(new GetItemsRequest { ObjectId = layers.ObjectId }, cancellationToken));
        var descriptions = await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = items.ObjectIds }, cancellationToken));

        // Assert
        await Assert.That(descriptions.Objects.Select(static item => item.Path)).IsEquivalentTo(["7.Layers[0]", "7.Layers[1]"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetItems_VariantsAndNull_DescribeTheirValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleLayer>(static layer => new ConfiguredDescriptor(configuration =>
            {
                configuration.Extension("Widths").Register(() => Variants.Values<double>(2).Add(layer.Width, "Core").Add(layer.Width / 2, "Finish"));
                configuration.Extension("Notes").Register(() => new List<string?> { "Check", null });
            }))
            .Build());

        client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.5) } });
        var widths = await client.OpenAsync("7.Layers[0].Widths", cancellationToken);
        var notes = await client.OpenAsync("7.Layers[0].Notes", cancellationToken);

        // Act
        var widthItems = await client.SendAsync(inspection => inspection.GetItemsAsync(new GetItemsRequest { ObjectId = widths.ObjectId }, cancellationToken));
        var noteItems = await client.SendAsync(inspection => inspection.GetItemsAsync(new GetItemsRequest { ObjectId = notes.ObjectId }, cancellationToken));
        var result = await client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [..widthItems.ObjectIds, ..noteItems.ObjectIds] }, cancellationToken));

        // Assert
        await Assert.That(result.Objects.Select(static item => (item.Name, item.Description))).IsEquivalentTo(new[] { ("0.5", "Core"), ("0.25", "Finish"), ("Check", null), ("null", null) }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetItems_CollectionThatEnumeratesOnce_ReturnsTheItemsOfItsValue(CancellationToken cancellationToken)
    {
        // Arrange
        var enumerationCount = 0;
        using var client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleLayer>(_ => new ConfiguredDescriptor(configuration => configuration.Extension("Parts").Register(EnumerateParts)))
            .Build());

        client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.5) } });
        var layer = await client.OpenAsync("7.Layers[0]", cancellationToken);

        // Act
        var members = await client.ReadAsync(layer.ObjectId, ["Parts"], cancellationToken);
        var parts = (CollectionValue)members[0].Value!;
        var items = await client.SendAsync(inspection => inspection.GetItemsAsync(new GetItemsRequest { ObjectId = parts.ObjectId }, cancellationToken));
        var valueEnumerationCount = enumerationCount;
        var openParts = await client.OpenAsync("7.Layers[0].Parts", cancellationToken);
        var openItems = await client.SendAsync(inspection => inspection.GetItemsAsync(new GetItemsRequest { ObjectId = openParts.ObjectId }, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(parts.ItemCount).IsEqualTo(5);
            await Assert.That(items.ObjectIds).Count().IsEqualTo(5);
            await Assert.That(valueEnumerationCount).IsEqualTo(1);
            await Assert.That(openParts.ItemCount).IsEqualTo(5);
            await Assert.That(openItems.ObjectIds).Count().IsEqualTo(5);
            await Assert.That(enumerationCount).IsEqualTo(2);
        }

        return;

        IEnumerable<string> EnumerateParts()
        {
            enumerationCount++;

            for (var i = 0; i < 5; i++)
            {
                yield return $"Part {i}";
            }
        }
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task GetItems_RefreshedCollection_ReturnsCurrentItems(bool isRead, CancellationToken cancellationToken)
    {
        // Arrange
        var partCount = 2;
        using var client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleLayer>(_ => new ConfiguredDescriptor(configuration => configuration.Extension("Parts").Register(() => Enumerable.Range(0, int.MaxValue).TakeWhile(index => index < partCount).Select(static index => $"Part {index}"))))
            .Build());

        client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.5) } });
        var layer = await client.OpenAsync("7.Layers[0]", cancellationToken);
        var partsId = isRead
            ? ((CollectionValue)(await client.ReadAsync(layer.ObjectId, ["Parts"], cancellationToken))[0].Value!).ObjectId
            : (await client.OpenAsync("7.Layers[0].Parts", cancellationToken)).ObjectId;

        var previousItems = await client.SendAsync(inspection => inspection.GetItemsAsync(new GetItemsRequest { ObjectId = partsId }, cancellationToken));
        await client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [partsId] }, cancellationToken));

        // Act
        partCount = 5;
        var items = await client.SendAsync(inspection => inspection.GetItemsAsync(new GetItemsRequest { ObjectId = partsId }, cancellationToken));
        var description = await client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [partsId] }, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(previousItems.ObjectIds).Count().IsEqualTo(2);
            await Assert.That(items.ObjectIds).Count().IsEqualTo(5);
            await Assert.That(description.Objects[0].ItemCount).IsEqualTo(5);
        }
    }

    [Test]
    public async Task Open_GeneratedType_ReturnsPublicTypeInEachText(CancellationToken cancellationToken)
    {
        // Arrange
        const string listType = "System.Collections.Generic.IList`1[System.Collections.Generic.IReadOnlyList`1[System.Int32]]";
        IReadOnlyList<IReadOnlyList<int>> groups = [[1, 2], [3, 4]];
        using var client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleLayer>(_ => new ConfiguredDescriptor(configuration => configuration.Extension("Groups").Register(() => groups)))
            .Build());

        client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.5) } });
        var layer = await client.OpenAsync("7.Layers[0]", cancellationToken);

        // Act
        var member = (await client.ReadAsync(layer.ObjectId, ["Groups"], cancellationToken))[0];
        var list = await client.OpenAsync("7.Layers[0].Groups", cancellationToken);
        var members = await client.ReadAsync(list.ObjectId, ["Count", "Missing"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.ReturnType).IsEqualTo(listType);
            await Assert.That(((CollectionValue)member.Value!).FirstItems).IsEquivalentTo(["IList<Int32>", "IList<Int32>"]);
            await Assert.That(list.Type).IsEqualTo(listType);
            await Assert.That(list.Name).IsEqualTo("IList<IReadOnlyList<Int32>>");
            await Assert.That(members[0].DeclaringType).IsEqualTo(listType);
            await Assert.That(members[1].Exception!.Message).IsEqualTo("The type 'IList<IReadOnlyList<Int32>>' does not contain the member 'Missing'.");
        }
    }

    [Test]
    public async Task GetItems_DeletedItem_ReturnsTheRemainingItems(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.4) { IsValid = false }, new SampleLayer("Air", 0.2) } });
        var layers = await _client.OpenAsync("7.Layers", cancellationToken);

        // Act
        var items = await _client.SendAsync(inspection => inspection.GetItemsAsync(new GetItemsRequest { ObjectId = layers.ObjectId }, cancellationToken));
        var descriptions = await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = items.ObjectIds }, cancellationToken));

        // Assert
        await Assert.That(descriptions.Objects.Select(static item => item.Path)).IsEquivalentTo(["7.Layers[1]"]);
    }

    [Test]
    public async Task GetMembers_OpenObject_ReturnsTheDeclaredMembersWithoutRevit(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWall { Id = 42 });
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var request = _client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter { IncludeUnsupported = true } }, cancellationToken);

        // Assert
        await Assert.That(request.IsCompleted).IsTrue();
        await Assert.That(_client.RevitThread.HasPostedAction).IsFalse();

        var members = (await request).Members;
        var constructionDay = members.Single(static member => member.Name == "ConstructionDay");
        var schedule = members.Single(static member => member.Name == "DescribeSchedule");

        using (Assert.Multiple())
        {
            await Assert.That(constructionDay.State).IsEqualTo(MemberState.Pending);
            await Assert.That(constructionDay.CanWrite).IsTrue();
            await Assert.That(constructionDay.ReturnType).IsEqualTo("System.DayOfWeek");
            await Assert.That(constructionDay.Options!).IsEquivalentTo(Enum.GetNames<DayOfWeek>());
            await Assert.That(schedule.State).IsEqualTo(MemberState.ArgumentsRequired);
            await Assert.That(schedule.Parameters!.Select(static parameter => parameter.Name)).IsEquivalentTo(["document", "day"], CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments("DescribeSchedule", new[] { "Document", "Enum Sunday" })]
    [Arguments("DescribeVisits", new[] { "Items of ElementId", "Items of Enum Sunday" })]
    [Arguments("DescribeInspection", new[] { "Text", "Number", "Enum Sunday" })]
    [Arguments("TryMeasure", new[] { "Unsupported", "Unsupported" })]
    [Arguments("GetField", new[] { "Unsupported" })]
    public async Task GetMembers_Method_StatesTheKindsOfTheArguments(string methodName, string[] expectedKinds, CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWall { Id = 42 });
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var result = await _client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter { IncludeUnsupported = true } }, cancellationToken);

        // Assert
        var method = result.Members.Single(member => member.Name == methodName);
        await Assert.That(method.Parameters!.Select(static parameter => $"{(parameter.IsCollection ? "Items of " : null)}{parameter.Kind} {parameter.Options?[0]}".TrimEnd())).IsEquivalentTo(expectedKinds, CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetMembers_ArgumentWithFixedValues_ContainsItsOptions(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWall { Id = 42 });
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var result = await _client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter { IncludeUnsupported = true } }, cancellationToken);

        // Assert
        var parameters = result.Members.Single(static member => member.Name == "DescribeRepair").Parameters!;

        using (Assert.Multiple())
        {
            await Assert.That(parameters[0].Options!).IsEquivalentTo(["true", "false"], CollectionOrdering.Matching);
            await Assert.That(parameters[1].Options!).IsEquivalentTo([..Enum.GetNames<DayOfWeek>(), "null"], CollectionOrdering.Matching).Because("the argument can be empty");
            await Assert.That(parameters.Select(static parameter => parameter.DefaultValue)).IsEquivalentTo(new string?[] { null, null }).Because("the method requires both arguments");
        }
    }

    [Test]
    [Arguments("ConstructionDay", true)]
    [Arguments("Material", false)]
    [Arguments("Supplier", false)]
    public async Task GetMembers_Member_IsWritableOnlyWithSetter(string memberName, bool isExpected, CancellationToken cancellationToken)
    {
        // Arrange
        using var client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleWall>(static _ => new ConfiguredDescriptor(static configuration => configuration.Extension("Supplier").Register(static () => "Brickworks")))
            .Build());

        client.Document.Add(new SampleWall { Id = 42 });
        var wall = await client.OpenAsync("42", cancellationToken);

        // Act
        var result = await client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter() }, cancellationToken);

        // Assert
        await Assert.That(result.Members.Single(member => member.Name == memberName).CanWrite).IsEqualTo(isExpected);
    }

    [Test]
    public async Task GetMembers_DerivedClass_StartsWithTheBaseClasses(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWall { Id = 42 });
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var result = await _client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter { IncludeFields = true, IncludePrivateMembers = true } }, cancellationToken);

        // Assert
        await Assert.That(result.Members.Select(static member => member.DeclaringType).Distinct()).IsEquivalentTo([typeof(SampleElement).FullName!, typeof(SampleWall).FullName!], CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetMembers_Filter_SelectsTheKindsOfMembers(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWall { Id = 42 });
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var publicMembers = await GetNamesAsync(new MemberFilter());
        var rootMembers = await GetNamesAsync(new MemberFilter { IncludeRootMembers = true });
        var publicMembersWithFields = await GetNamesAsync(new MemberFilter { IncludeFields = true });
        var privateMembers = await GetNamesAsync(new MemberFilter { IncludeFields = true, IncludePrivateMembers = true });
        var allMembers = await GetNamesAsync(new MemberFilter { IncludeFields = true, IncludePrivateMembers = true, IncludeRootMembers = true, IncludeStaticMembers = true, IncludeUnsupported = true });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(publicMembers).Contains("Demolish").And.Contains("Name");
            await Assert.That(publicMembers).DoesNotContain("_flipCount").And.DoesNotContain("IsInTransaction").And.DoesNotContain("FindNeighbor").And.DoesNotContain("ListFields");
            await Assert.That(publicMembers).DoesNotContain("GetHashCode");
            await Assert.That(rootMembers.Except(publicMembers)).IsEquivalentTo(["ToString", "GetHashCode", "GetType"]);
            await Assert.That(publicMembersWithFields).IsEquivalentTo(publicMembers).Because("a wall has only private fields");
            await Assert.That(privateMembers).Contains("_flipCount").And.Contains("IsInTransaction");
            await Assert.That(allMembers).Contains("_flipCount").And.Contains("IsInTransaction").And.Contains("FindNeighbor").And.Contains("ListFields").And.Contains("ReferenceEquals");
        }

        return;

        async Task<string[]> GetNamesAsync(MemberFilter filter)
        {
            var result = await _client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = filter }, cancellationToken);

            return result.Members.Select(static member => member.Name).ToArray();
        }
    }

    [Test]
    public async Task GetMembers_RootMembers_PrecedeTheMembersOfTheClass(CancellationToken cancellationToken)
    {
        // Arrange
        using var client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleLayer>(static _ => new ConfiguredDescriptor(static configuration => configuration.Extension("Supplier").Register(static () => "Brickworks")))
            .Build());

        var wallType = client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.5) } });
        var layer = await client.OpenAsync("7.Layers[0]", cancellationToken);

        // Act
        var result = await client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = layer.ObjectId, Filter = new MemberFilter { IncludeRootMembers = true } }, cancellationToken);
        var values = await client.ReadAsync(layer.ObjectId, ["GetHashCode()", "Supplier"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Members.Select(static member => member.DeclaringType).Distinct()).IsEquivalentTo(["System.Object", typeof(SampleLayer).FullName!], CollectionOrdering.Matching);
            await Assert.That(result.Members.Single(static member => member.Name == "Supplier").DeclaringType).IsEqualTo(typeof(SampleLayer).FullName);
            await Assert.That(values.Select(static member => member.DeclaringType)).IsEquivalentTo(["System.Object", typeof(SampleLayer).FullName!], CollectionOrdering.Matching);
            await Assert.That(((NumberValue)values[0].Value!).Value).IsEqualTo(wallType.Layers[0].GetHashCode());
        }
    }

    [Test]
    public async Task GetMembers_ObjectWithoutDescription_ReturnsTheSameDeclaredMembers(CancellationToken cancellationToken)
    {
        // Arrange
        var wallType = _client.Document.Add(new SampleWallType { Id = 7 });
        _client.Document.Add(new SampleWall { Id = 42, WallType = wallType });
        var wall = await _client.OpenAsync("42", cancellationToken);
        var values = await _client.ReadAsync(wall.ObjectId, ["WallType"], cancellationToken);
        var request = new GetMembersRequest { ObjectId = ((ObjectValue)values[0].Value!).ObjectId, Filter = new MemberFilter { IncludeFields = true, IncludePrivateMembers = true, IncludeRootMembers = true, IncludeUnsupported = true } };

        // Act
        var declaredMembers = await _client.Inspection.GetMembersAsync(request, cancellationToken);
        await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [request.ObjectId] }, cancellationToken));
        var describedMembers = await _client.Inspection.GetMembersAsync(request, cancellationToken);

        // Assert
        await Assert.That(declaredMembers.Members).IsEquivalentTo(describedMembers.Members);
    }

    [Test]
    public async Task GetMembers_TypeWithoutDescription_ReturnsTheSameDeclaredMembers(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Identifiers.Objects["Types"] = new[] { typeof(SampleRoom) };
        var types = await _client.OpenAsync("Types", cancellationToken);
        var items = await _client.SendAsync(inspection => inspection.GetItemsAsync(new GetItemsRequest { ObjectId = types.ObjectId }, cancellationToken));
        var request = new GetMembersRequest { ObjectId = items.ObjectIds[0], Filter = new MemberFilter { IncludeUnsupported = true } };

        // Act
        var declaredMembers = await _client.Inspection.GetMembersAsync(request, cancellationToken);
        await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [request.ObjectId] }, cancellationToken));
        var describedMembers = await _client.Inspection.GetMembersAsync(request, cancellationToken);

        // Assert
        await Assert.That(declaredMembers.Members).IsEquivalentTo(describedMembers.Members);
    }
}
