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
using Avalonia;
using Avalonia.Media.Imaging;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Inspection.Values;
using RevitLookup.Playground.Revit.Editing;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using StreamJsonRpc;
using StreamJsonRpc.Protocol;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Revit.Tests.Inspection;

internal sealed class EmulatedInspectionTests
{
    private const string Wall = "875211";
    private const string Door = "350211";
    private const string Level = "525211";
    private const string Room = "675211";

    [Test]
    [Arguments($"{Wall}.WallType.GetCompoundStructure()", "Autodesk.Revit.DB.CompoundStructure", "CompoundStructure")]
    [Arguments($"{Wall}.Parameters[\"Length\"].Definition", "Autodesk.Revit.DB.InternalDefinition", "CURVE_ELEM_LENGTH")]
    [Arguments($"{Wall}.Parameters[\"CURVE_ELEM_LENGTH\"].Definition", "Autodesk.Revit.DB.InternalDefinition", "CURVE_ELEM_LENGTH")]
    [Arguments($"{Wall}.Parameters[\"Studs at 16\\\"\"].Definition", "Autodesk.Revit.DB.InternalDefinition", "Studs at 16\"")]
    [Arguments("575211.Color", "Autodesk.Revit.DB.Color", "#AA5C46")]
    [Arguments($"{Wall}.Parameters[\"Length\"].GetUnitTypeId()", "Autodesk.Revit.DB.ForgeTypeId", "autodesk.unit.unit:millimeters-1.0.0")]
    [Arguments($"{Wall}.Geometry[\"Active view\"][0].Faces[2]", "Autodesk.Revit.DB.PlanarFace", "PlanarFace")]
    [Arguments($"{Room}.Level", "Autodesk.Revit.DB.Level", "Level 1")]
    [Arguments("Document.ActiveView", "Autodesk.Revit.DB.ViewPlan", "Floor Plan: Level 1")]
    [Arguments("Ribbon[\"Architecture\"][\"Build\"][\"Wall\"]", "Autodesk.Windows.RibbonButton", "Wall")]
    [Arguments("Commands[\"ArchitecturalWall\"]", "Autodesk.Revit.UI.RevitCommandId", "Architectural Wall")]
    public async Task Open_Path_ReturnsObject(string path, string expectedType, string expectedName, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var openObject = await connection.OpenAsync(path, cancellationToken);
        var sameObject = await connection.OpenAsync(openObject.Path, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(openObject.Type).IsEqualTo(expectedType);
            await Assert.That(openObject.Name).IsEqualTo(expectedName);
            await Assert.That(sameObject.Type).IsEqualTo(expectedType);
        }
    }

    [Test]
    public async Task Open_PathOfWall_ReturnsValuesOfModel(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = connection.Addin.Revit.Session.ActiveDocument!.Walls[0];

        // Act
        var openWall = await connection.OpenAsync(Wall, cancellationToken);
        var wallType = await connection.OpenAsync($"{Wall}.WallType", cancellationToken);
        var orientation = await connection.OpenAsync($"{Wall}.Orientation", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((openWall.Type, openWall.Name)).IsEqualTo(("Autodesk.Revit.DB.Wall", wall.Name));
            await Assert.That((wallType.Type, wallType.Name)).IsEqualTo(("Autodesk.Revit.DB.WallType", wall.Name));
            await Assert.That((orientation.Type, orientation.Name)).IsEqualTo(("Autodesk.Revit.DB.XYZ", new RevitValues(new RevitUnits()).ConvertValue(GetOrientation(wall))!.Text));
        }
    }

    [Test]
    [Arguments($"{Wall}.GetSideFaces[\"Interior\"]")]
    [Arguments("8300.GetCompoundStructure()")]
    public async Task Open_PathWithMethod_ReturnsSamePath(string path, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var openObject = await connection.OpenAsync(path, cancellationToken);

        // Assert
        await Assert.That(openObject.Path).IsEqualTo(path);
    }

    [Test]
    [Arguments("999999999", "999999999")]
    [Arguments($"{Wall}.WallTipe.Name", "WallTipe")]
    [Arguments($"{Wall}.Flip()", "Flip")]
    [Arguments($"{Wall}.CurtainGrid", "CurtainGrid")]
    [Arguments($"{Wall}.Parameters[\"Lenght\"]", "[\"Lenght\"]")]
    [Arguments("875211..WallType", "875211..WallType")]
    [Arguments("", "")]
    public async Task Open_WrongPath_NamesMissingPart(string path, string expectedPart, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.OpenAsync(path, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = expectedPart });
    }

    [Test]
    public async Task Describe_ShouldFailReading_ThrowsExceptionOnlyForElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var document = await connection.OpenAsync("Document", cancellationToken);
        connection.Addin.Revit.Session.ShouldFailReading = true;

        // Act
        var exception = await Assert.That(() => connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [wall.ObjectId] }, cancellationToken)).Throws<RemoteInvocationException>();
        var result = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [document.ObjectId] }, cancellationToken);

        // Assert
        var error = exception!.DeserializedErrorData as CommonErrorData;

        using (Assert.Multiple())
        {
            await Assert.That(error?.TypeName).IsEqualTo("Autodesk.Revit.Exceptions.InternalException");
            await Assert.That(error?.Message).IsEqualTo(exception.Message);
            await Assert.That(result.Objects.Single().Name).IsEqualTo(document.Name);
        }
    }

    [Test]
    public async Task Describe_Wall_ContainsClassesPreviewAndActions(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(wall.BaseTypes.Take(2)).IsEquivalentTo(["Autodesk.Revit.DB.HostObject", "Autodesk.Revit.DB.Element"]);
            await Assert.That(wall.Element).IsEqualTo(new ElementReference { DocumentId = "d:1", ElementId = 875211 });
            await Assert.That(wall.PreviewKind).IsEqualTo(PreviewKind.CompoundStructure);
            await Assert.That(wall.Actions.Select(static action => action.Id)).IsEquivalentTo(["select", "show", "delete"], CollectionOrdering.Matching);
            await Assert.That(wall.Actions[^1]).IsEqualTo(new ObjectAction { Id = "delete", Name = "Delete", Shortcut = "Delete", CanExecute = true, ChangesModel = true });
        }
    }

    [Test]
    public async Task Describe_SeveralObjects_ContainsNoActions(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var door = await connection.OpenAsync(Door, cancellationToken);

        // Act
        var wallResult = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [wall.ObjectId] }, cancellationToken);
        var result = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [wall.ObjectId, door.ObjectId] }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(wallResult.Objects[0].Actions).IsNotEmpty();
            await Assert.That(result.Objects.Select(static description => description.ObjectId)).IsEquivalentTo([wall.ObjectId, door.ObjectId]);
            await Assert.That(result.Objects.SelectMany(static description => description.Actions)).IsEmpty();
        }
    }

    [Test]
    [Arguments(2022, false)]
    [Arguments(2023, true)]
    public async Task Describe_RevitVersion_ContainsOnlyItsActions(int revitVersion, bool canSelectGeometry, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, revitVersion);

        // Act
        var face = await connection.OpenAsync($"{Wall}.Geometry[0][0].Faces[0]", cancellationToken);

        // Assert
        await Assert.That(face.Actions.Any(static action => action.Id == "select")).IsEqualTo(canSelectGeometry);
    }

    [Test]
    [Arguments("Application")]
    [Arguments("Document")]
    [Arguments("UIApplication")]
    public async Task Read_ObjectWithEvents_NamesTheirHandlers(string path, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var openObject = await connection.OpenAsync(path, cancellationToken);

        // Act
        var members = await connection.ReadAsync(openObject.ObjectId, cancellationToken);
        var events = members.Where(static member => member.Kind is MemberKind.Event).ToArray();

        // Assert
        await Assert.That(events).IsNotEmpty();
        await Assert.That(events.Where(static member => member.Value?.Text is not { } name || !name.Contains("EventHandler", StringComparison.Ordinal) || name.Any(static letter => letter is '.' or '`' or '[')).Select(static member => member.Name)).IsEmpty();
    }

    [Test]
    public async Task GetMembers_Filter_AddsSelectedKinds(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var defaultMembers = await GetMembersAsync(new MemberFilter());
        var unsupportedMembers = await GetMembersAsync(new MemberFilter { IncludeUnsupported = true });
        var staticMembers = await GetMembersAsync(new MemberFilter { IncludeStaticMembers = true, IncludeUnsupported = true });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(defaultMembers.All(static member => member.State is MemberState.Pending or MemberState.Deferred)).IsTrue();
            await Assert.That(defaultMembers.All(static member => member.Attributes is null)).IsTrue();
            await Assert.That(unsupportedMembers.Any(static member => member is { Name: "Dispose", State: MemberState.Disabled })).IsTrue();
            await Assert.That(unsupportedMembers.Any(static member => member.State is MemberState.ArgumentsRequired)).IsTrue();
            await Assert.That(staticMembers.Any(static member => member.Attributes?.Contains(MemberAttribute.Static) is true)).IsTrue();
            await Assert.That(staticMembers.Any(static member => member.DeclaringType == "System.Object")).IsFalse();
        }

        async Task<IReadOnlyList<InspectedMember>> GetMembersAsync(MemberFilter filter)
        {
            return (await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = filter }, cancellationToken)).Members;
        }
    }

    [Test]
    [Arguments(Wall, "Autodesk.Revit.DB.Element")]
    [Arguments($"{Wall}.Category", "Autodesk.Revit.DB.APIObject")]
    public async Task GetMembers_RootMembers_PrecedeBaseClasses(string path, string expectedBaseClass, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var openObject = await connection.OpenAsync(path, cancellationToken);

        // Act
        var rootMembers = await GetMembersAsync(new MemberFilter { IncludeRootMembers = true });
        var allMembers = await GetMembersAsync(new MemberFilter { IncludeRootMembers = true, IncludeStaticMembers = true, IncludeUnsupported = true });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rootMembers.Select(static member => member.DeclaringType).Distinct().Take(2)).IsEquivalentTo(["System.Object", expectedBaseClass], CollectionOrdering.Matching);
            await Assert.That(GetRootNames(rootMembers)).IsEquivalentTo(["GetType", "ToString", "GetHashCode"]);
            await Assert.That(GetRootNames(allMembers)).IsEquivalentTo(["GetType", "ToString", "Equals", "Equals", "ReferenceEquals", "GetHashCode"]);
            await Assert.That(openObject.BaseTypes).DoesNotContain("System.Object");
        }

        return;

        static IEnumerable<string> GetRootNames(IReadOnlyList<InspectedMember> members)
        {
            return members.Where(static member => member.DeclaringType == "System.Object").Select(static member => member.Name);
        }

        async Task<IReadOnlyList<InspectedMember>> GetMembersAsync(MemberFilter filter)
        {
            return (await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = openObject.ObjectId, Filter = filter }, cancellationToken)).Members;
        }
    }

    [Test]
    public async Task Read_RootMembers_ReturnsValuesOfObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var walls = connection.Addin.Revit.Session.ActiveDocument!.Walls;
        var wall = await connection.OpenAsync($"{walls[0].Id}", cancellationToken);
        var otherWall = await connection.OpenAsync($"{walls[1].Id}", cancellationToken);

        // Act
        var members = await connection.ReadAsync(wall.ObjectId, cancellationToken, "ToString()", "GetHashCode()", "GetType()");
        var otherMembers = await connection.ReadAsync(otherWall.ObjectId, cancellationToken, "GetHashCode()");
        var type = await connection.OpenAsync($"{wall.Path}.GetType()", cancellationToken);
        var typeMembers = await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = type.ObjectId, Filter = new MemberFilter { IncludeUnsupported = true } }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value).IsEqualTo(new TextValue { Text = "Autodesk.Revit.DB.Wall" });
            await Assert.That(members[1].Value).IsNotEqualTo(otherMembers[0].Value);
            await Assert.That((members[2].Value as ObjectValue)?.Text).IsEqualTo("Autodesk.Revit.DB.Wall");
            await Assert.That(typeMembers.Members).IsNotEmpty().And.All(static member => member.Attributes!.Contains(MemberAttribute.Static));
        }
    }

    [Test]
    public async Task Read_TimeLimit_LeavesSlowMembersToNextRequests(CancellationToken cancellationToken)
    {
        // Arrange
        const int timeLimitMilliseconds = 100;
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, clock: new DelayClock());
        connection.Addin.Revit.Session.MemberDelay = new SlowMembers(TimeSpan.FromMilliseconds(120), "Width", "Flipped", "Location");
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var pendingNames = (await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter() }, cancellationToken)).Members
            .Where(static member => member is { State: MemberState.Pending, Kind: not MemberKind.Parameter })
            .Select(static member => member.Name)
            .ToArray();

        // Act
        var requestCount = 0;
        while (pendingNames.Length > 0)
        {
            var result = await connection.Client.Inspection.ReadMembersAsync(new ReadMembersRequest { ObjectIds = [wall.ObjectId], MemberPaths = pendingNames, MaxItemCount = 3, MaxTextLength = 100, TimeLimitMilliseconds = timeLimitMilliseconds }, cancellationToken);
            pendingNames = result.Objects[0].Members.Where(static member => member.State is MemberState.Pending).Select(static member => member.Name).ToArray();
            requestCount++;
        }

        // Assert
        await Assert.That(requestCount).IsEqualTo(4).Because("each request ends after a slow member, and the last one reads the remaining members");
    }

    [Test]
    public async Task Read_SlowMember_CompletesAfterItsTime(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, clock: TimeProvider.System);
        connection.Addin.Revit.Session.MemberDelay = CreateDelay(minimum: 100, maximum: 100);
        var inspection = connection.Addin.CreateCommandContracts().Inspection!;
        var wall = await inspection.OpenAsync(new OpenObjectRequest { Path = Wall }, cancellationToken);

        // Act
        var request = inspection.ReadMembersAsync(new ReadMembersRequest { ObjectIds = [wall.ObjectId], MemberPaths = ["Flipped", "Width"], MaxItemCount = 3, MaxTextLength = 100, TimeLimitMilliseconds = 50 }, cancellationToken);
        var isCompletedBefore = request.IsCompleted;
        var members = (await request).Objects[0].Members;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isCompletedBefore).IsFalse();
            await Assert.That(members[0].ComputationMilliseconds!.Value).IsGreaterThanOrEqualTo(100);
            await Assert.That(members[1].State).IsEqualTo(MemberState.Pending);
        }
    }

    [Test]
    [Arguments("Id")]
    [Arguments("Width")]
    [Arguments("GetHostWallId()")]
    [Arguments("Geometry")]
    [Arguments("GetJoinedElements")]
    [Arguments("Parameters[\"Length\"]")]
    public async Task Read_MemberDelay_AppliesToEachMember(string memberPath, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, clock: new DelayClock());
        connection.Addin.Revit.Session.MemberDelay = CreateDelay(minimum: 100, maximum: 100);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var member = (await connection.ReadAsync(wall.ObjectId, cancellationToken, memberPath))[0];

        // Assert
        await Assert.That(member.State).IsEqualTo(MemberState.Evaluated);
        await Assert.That(member.ComputationMilliseconds!.Value).IsGreaterThanOrEqualTo(100);
    }

    [Test]
    public async Task Evaluate_MemberDelay_AppliesToCallWithArguments(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, clock: new DelayClock());
        connection.Addin.Revit.Session.MemberDelay = CreateDelay(minimum: 100, maximum: 100);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var member = await EvaluateAsync(connection, wall, "IsWrappingAtLocationAllowed", ["1"], cancellationToken);

        // Assert
        await Assert.That(member.ComputationMilliseconds!.Value).IsEqualTo(100);
    }

    [Test]
    public async Task Read_RangeOfMemberDelay_TakesOtherTimeInEachReading(CancellationToken cancellationToken)
    {
        // Arrange
        const int readingCount = 5;
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, clock: new DelayClock());
        connection.Addin.Revit.Session.MemberDelay = CreateDelay(minimum: 100, maximum: 1_000);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var times = new List<double>();
        for (var reading = 0; reading < readingCount; reading++)
        {
            var member = await EvaluateAsync(connection, wall, "IsWrappingAtLocationAllowed", ["1"], cancellationToken);
            times.Add(member.ComputationMilliseconds!.Value);
        }

        // Assert
        await Assert.That(times.Distinct()).Count().IsGreaterThan(1);
        await Assert.That(times).All(static time => time is >= 100 and <= 1_000);
    }

    [Test]
    public async Task Read_WallMembers_ContainsEachKindOfNull(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var members = await connection.ReadAsync(wall.ObjectId, cancellationToken);
        var values = members.Select(static member => member.Value).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(values.Any(static value => value is NullValue { Shape: NullShape.Object })).IsTrue();
            await Assert.That(values.Any(static value => value is NullValue { Shape: NullShape.Text })).IsTrue();
            await Assert.That(values.Any(static value => value is InvalidElementIdValue)).IsTrue();
            await Assert.That(values.Any(static value => value is QuantityValue)).IsTrue();
            await Assert.That(values.Any(static value => value is CollectionValue { ItemCount: 0 })).IsTrue();
            await Assert.That(members.Any(static member => member.State is MemberState.Failed)).IsTrue();
        }
    }

    [Test]
    public async Task Read_SecondTime_ReturnsSameValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var firstConnection = await EmulatedConnection.OpenAsync(cancellationToken);
        using var secondConnection = await EmulatedConnection.OpenAsync(cancellationToken);
        var firstDoor = await firstConnection.OpenAsync(Door, cancellationToken);
        var secondDoor = await secondConnection.OpenAsync(Door, cancellationToken);

        // Act
        var firstMembers = await firstConnection.ReadAsync(firstDoor.ObjectId, cancellationToken);
        var secondMembers = await secondConnection.ReadAsync(secondDoor.ObjectId, cancellationToken);

        // Assert
        await Assert.That(firstMembers.Select(Describe)).IsEquivalentTo(secondMembers.Select(Describe));

        static string Describe(InspectedMember member)
        {
            return $"{member.Name} {member.State} {member.Value?.Text} {member.Exception?.Message}";
        }
    }

    [Test]
    public async Task Read_PathsOfSeveralObjects_ReturnsMembersInOrder(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var door = await connection.OpenAsync(Door, cancellationToken);
        var typeName = connection.Addin.Revit.Session.ActiveDocument!.Walls[0].Name;

        // Act
        var result = await connection.Client.Inspection.ReadMembersAsync(new ReadMembersRequest { ObjectIds = [wall.ObjectId, door.ObjectId], MemberPaths = ["Id", "WallType.Name"], MaxItemCount = 0, MaxTextLength = 8, TimeLimitMilliseconds = 1000 }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Objects.Select(static members => members.ObjectId)).IsEquivalentTo([wall.ObjectId, door.ObjectId]);
            await Assert.That(result.Objects[0].Members[0].Value!.Text).IsEqualTo(Wall);
            await Assert.That(result.Objects[0].Members[1].Value).IsEqualTo(new TextValue { Text = typeName[..8], Length = typeName.Length });
            await Assert.That(result.Objects[1].Members[1].State).IsEqualTo(MemberState.Failed);
        }
    }

    [Test]
    public async Task Read_PathsOfItems_ReturnsObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var walls = connection.Addin.Revit.Session.ActiveDocument!.GetElements("Walls");
        var category = await connection.OpenAsync($"{walls[0].Id}.Category", cancellationToken);

        // Act
        var result = await connection.Client.Inspection.ReadMembersAsync(new ReadMembersRequest { ObjectIds = [category.ObjectId], MemberPaths = ["GetElements[1]", $"GetElements[{walls.Count}]"], MaxItemCount = 0, MaxTextLength = 80, TimeLimitMilliseconds = 1000 }, cancellationToken);

        // Assert
        var members = result.Objects[0].Members;
        var item = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [members[0].Value is ObjectValue value ? value.ObjectId : string.Empty] }, cancellationToken);

        using (Assert.Multiple())
        {
            await Assert.That(item.Objects[0].Element!.ElementId).IsEqualTo(walls[1].Id);
            await Assert.That(members[1].State).IsEqualTo(MemberState.Failed);
        }
    }

    [Test]
    public async Task GetItems_CategoryOfLargeModel_ReturnsAllElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, modelSize: ModelSize.Large);
        var wall = connection.Addin.Revit.Session.ActiveDocument!.GetElements("Walls")[0];
        var elements = await connection.OpenAsync($"{wall.Id}.Category.GetElements()", cancellationToken);

        // Act
        var items = await connection.Client.Inspection.GetItemsAsync(new GetItemsRequest { ObjectId = elements.ObjectId }, cancellationToken);

        // Assert
        await Assert.That(items.ObjectIds.Count).IsEqualTo(wall.Document.GetElements("Walls").Count);
        await Assert.That(items.ObjectIds.Count).IsGreaterThan(10_000);
    }

    [Test]
    public async Task GetItems_ObjectWithEnumerator_ReturnsItsItems(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var geometry = await connection.OpenAsync($"{Wall}.Geometry[0]", cancellationToken);

        // Act
        var items = await connection.Client.Inspection.GetItemsAsync(new GetItemsRequest { ObjectId = geometry.ObjectId }, cancellationToken);
        var item = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = items.ObjectIds }, cancellationToken);

        // Assert
        await Assert.That(item.Objects.Select(inspectedObject => inspectedObject.Type)).IsEquivalentTo(["Autodesk.Revit.DB.Solid"]);
    }

    [Test]
    public async Task GetItems_CurveLoop_ReturnsItsCurves(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var curveLoop = await connection.OpenAsync($"{Wall}.Geometry[0][0].Faces[0].GetEdgesAsCurveLoops()[0]", cancellationToken);

        // Act
        var items = await connection.Client.Inspection.GetItemsAsync(new GetItemsRequest { ObjectId = curveLoop.ObjectId }, cancellationToken);
        var curves = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = items.ObjectIds }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(curveLoop.ItemCount).IsEqualTo(4);
            await Assert.That(((ObjectValue)curveLoop.Value!).Quantity).IsNotNull();
            await Assert.That(curves.Objects.Select(static curve => curve.Type)).IsEquivalentTo(Enumerable.Repeat("Autodesk.Revit.DB.Line", 4));
            await Assert.That(curves.Objects.Select(static curve => ((ObjectValue)curve.Value!).Quantity)).DoesNotContain((QuantityValue?)null);
        }
    }

    [Test]
    public async Task Evaluate_Flip_ChangesWallOnlyInTransaction(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var sample = connection.Addin.Revit.Session.ActiveDocument!.Walls[0];
        var isFlipped = ((Wall)sample.Object).Flipped;
        var orientation = GetOrientation(sample);

        // Act
        var deferredMember = await connection.Client.Inspection.EvaluateAsync(new EvaluateMemberRequest { ObjectId = wall.ObjectId, MemberName = "Flip", Arguments = [], IsInTransaction = false, MaxItemCount = 3, MaxTextLength = 1000 }, cancellationToken);
        var valuesBefore = await connection.ReadAsync(wall.ObjectId, cancellationToken, "Flipped", "Orientation");
        var evaluatedMember = await connection.Client.Inspection.EvaluateAsync(new EvaluateMemberRequest { ObjectId = wall.ObjectId, MemberName = "Flip", Arguments = [], IsInTransaction = true, MaxItemCount = 3, MaxTextLength = 1000 }, cancellationToken);
        var valuesAfter = await connection.ReadAsync(wall.ObjectId, cancellationToken, "Flipped", "Orientation");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(deferredMember.State).IsEqualTo(MemberState.Deferred);
            await Assert.That(evaluatedMember.Value).IsTypeOf<VoidValue>();
            await Assert.That((valuesBefore[0].Value as BooleanValue)?.Value).IsEqualTo(isFlipped);
            await Assert.That((valuesAfter[0].Value as BooleanValue)?.Value).IsEqualTo(!isFlipped);
            await Assert.That(GetCoordinates(valuesBefore[1])).IsEqualTo((orientation.X, orientation.Y, orientation.Z));
            await Assert.That(GetCoordinates(valuesAfter[1])).IsEqualTo((-orientation.X, -orientation.Y, orientation.Z));
        }

        static (double X, double Y, double Z)? GetCoordinates(InspectedMember member) => member.Value is VectorValue vector ? (vector.X, vector.Y, vector.Z) : null;
    }

    [Test]
    public async Task Evaluate_LookupParameter_ReturnsParameterOfElement(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var member = await EvaluateAsync(connection, wall, "LookupParameter", ["Comments"], cancellationToken);
        var otherMember = await EvaluateAsync(connection, wall, "LookupParameter", ["Missing"], cancellationToken);
        var uncalledMember = await EvaluateAsync(connection, wall, "LookupParameter", [], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((member.Value as ObjectValue)?.Text).IsEqualTo("Comments");
            await Assert.That(otherMember.Value).IsTypeOf<NullValue>();
            await Assert.That(uncalledMember.State).IsEqualTo(MemberState.ArgumentsRequired);
        }
    }

    [Test]
    [Arguments("GetAttachmentIds", "Top", MemberState.Evaluated, null)]
    [Arguments("IsWrappingAtLocationAllowed", "1", MemberState.Evaluated, null)]
    [Arguments("AllowWrappingAtLocation", "1", MemberState.Deferred, null)]
    [Arguments("EvaluateParameterValues", "1001, 1002", MemberState.Evaluated, null)]
    [Arguments("GetChangeTypeParameter", "-1", MemberState.Evaluated, null)]
    [Arguments("GetChangeTypeParameter", "Mark", MemberState.Failed, "The arguments (Mark) do not match the parameters of 'GetChangeTypeParameter'.")]
    public async Task Evaluate_Argument_RequiresValueOfParameterType(string memberName, string argument, MemberState expectedState, string? expectedMessage, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var member = await EvaluateAsync(connection, wall, memberName, [argument], cancellationToken);

        // Assert
        await Assert.That(member.State).IsEqualTo(expectedState);
        await Assert.That(member.Exception?.Message).IsEqualTo(expectedMessage);
    }

    [Test]
    [Arguments("d:2")]
    [Arguments("")]
    public async Task Evaluate_DocumentArgument_AcceptsOpenDocument(string text, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        connection.Addin.Revit.OpenDocument(ModelSize.Empty);

        // Act
        var member = await EvaluateAsync(connection, wall, "IsValidTargetAttachment", [text, "1001"], cancellationToken);

        // Assert
        await Assert.That(member.State).IsEqualTo(MemberState.Evaluated);
    }

    [Test]
    [Arguments(Wall, "GetAttachmentIds", new[] { "Middle" }, "attachmentLocation", "Enter the name of a value of AttachmentLocation.")]
    [Arguments(Wall, "IsWrappingAtLocationAllowed", new[] { "1.5" }, "locationIndex", "Enter a whole number from -2147483648 to 2147483647.")]
    [Arguments(Wall, "EvaluateParameterValues", new[] { "444, x" }, "parameterIds", "Enter the ID of an element.")]
    [Arguments(Level, "CanBeVisibleInView", new[] { "999" }, "view", "The document doesn't contain an object of the class View with the ID 999.")]
    [Arguments(Level, "CanBeVisibleInView", new[] { Wall }, "view", $"The document doesn't contain an object of the class View with the ID {Wall}.")]
    [Arguments(Wall, "IsValidTargetAttachment", new[] { "d:9", "1001" }, "doc", "Revit closed the document. Select another one.")]
    public async Task Evaluate_WrongArgument_FailsWithItsParameter(string objectPath, string memberName, string[] arguments, string expectedName, string expectedMessage, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var item = await connection.OpenAsync(objectPath, cancellationToken);

        // Act
        var exception = await Assert.That(() => EvaluateAsync(connection, item, memberName, arguments, cancellationToken)).Throws<RemoteInvocationException>();

        // Assert
        await Assert.That(exception!.DeserializedErrorData).IsEqualTo(new InvalidArgumentError { ParameterName = expectedName, Message = expectedMessage });
    }

    [Test]
    [Arguments("EvaluateParameterValues", ArgumentKind.ElementId, null)]
    [Arguments("GetAttachmentIds", ArgumentKind.Enum, "Base")]
    [Arguments("DeleteSubelements", ArgumentKind.Unsupported, null)]
    public async Task GetMembers_Method_StatesKindOfArgument(string methodName, ArgumentKind expectedKind, string? expectedName, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var result = await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter { IncludeUnsupported = true } }, cancellationToken);

        // Assert
        var parameter = result.Members.Single(member => member.Name == methodName).Parameters![0];
        await Assert.That((parameter.Kind, parameter.Options?[0])).IsEqualTo((expectedKind, expectedName));
    }

    [Test]
    public async Task GetMembers_Wall_StartsWithBaseClasses(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var result = await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter() }, cancellationToken);

        // Assert
        await Assert.That(result.Members.Where(static member => member.Kind is not MemberKind.Parameter).Select(static member => member.DeclaringType).Distinct()).IsEquivalentTo(["Autodesk.Revit.DB.Element", "Autodesk.Revit.DB.HostObject", "Autodesk.Revit.DB.Wall"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Evaluate_GetElement_SelectsOverloadByArgument(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var document = await connection.OpenAsync("Document", cancellationToken);
        var wall = connection.Addin.Revit.Session.ActiveDocument!.Walls[0];

        // Act
        var memberById = await EvaluateAsync(connection, document, "GetElement", [$"{wall.Id}"], cancellationToken);
        var memberByUniqueId = await EvaluateAsync(connection, document, "GetElement", [wall.UniqueId], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(memberById.Parameters![0].Type).IsEqualTo("Autodesk.Revit.DB.ElementId");
            await Assert.That(memberByUniqueId.Parameters![0].Type).IsEqualTo("System.String");
            await Assert.That(memberById.Value!.Text).IsEqualTo(memberByUniqueId.Value!.Text);
        }
    }

    [Test]
    public async Task Evaluate_NameOfParameter_IsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Inspection.EvaluateAsync(new EvaluateMemberRequest { ObjectId = wall.ObjectId, MemberName = "Length", Arguments = [], IsInTransaction = false, MaxItemCount = 3, MaxTextLength = 1000 }, cancellationToken));

        // Assert
        await Assert.That(error).IsTypeOf<NotFoundError>();
    }

    [Test]
    public async Task Read_SharedParametersWithSameName_HaveDifferentPaths(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var result = await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter() }, cancellationToken);
        var parameters = result.Members.Where(static member => member is { Kind: MemberKind.Parameter, Name: "Fire Compartment" }).ToArray();
        var expectedTexts = connection.Addin.Revit.Session.ActiveDocument!.Walls[0].Parameters.Where(static parameter => parameter.Name == "Fire Compartment").Select(static parameter => parameter.ValueText!);

        // Act
        var members = await connection.ReadAsync(wall.ObjectId, cancellationToken, [.. parameters.Select(InspectionPath.CreateMemberPath)]);
        var parameter = await connection.OpenAsync($"{Wall}.{InspectionPath.CreateMemberPath(parameters[1])}", cancellationToken);
        var guid = await connection.ReadAsync(parameter.ObjectId, cancellationToken, "GUID");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Select(static member => member.Value!.Text)).IsEquivalentTo(expectedTexts, CollectionOrdering.Matching);
            await Assert.That(guid[0].Value!.Text).IsEqualTo(parameters[1].Guid!.Value.ToString());
        }
    }

    [Test]
    public async Task GetMembers_ParameterWithUniqueName_HasNoGuid(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var result = await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter() }, cancellationToken);

        // Assert
        await Assert.That(result.Members.Where(static member => member.Guid is not null).Select(static member => member.Name)).IsEquivalentTo(["Fire Compartment", "Fire Compartment"]);
    }

    [Test]
    public async Task GetPreview_WallAndRoom_ReturnsDrawings(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var room = await connection.OpenAsync(Room, cancellationToken);
        var width = await connection.ReadAsync(wall.ObjectId, cancellationToken, "WallType.Parameters[\"Width\"]");

        // Act
        var wallPreview = (CompoundStructurePreview)await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = wall.ObjectId }, cancellationToken);
        var roomPreview = (RoomBoundaryPreview)await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = room.ObjectId }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(wallPreview.Layers.Sum(static layer => layer.WidthMillimeters)).IsEqualTo(((QuantityValue)width[0].Value!).Value).Within(1e-9);
            await Assert.That(wallPreview.Layers.Select(static layer => layer.MaterialElement)).DoesNotContain(static material => material is null);
            await Assert.That(roomPreview.Loops.Single().Segments).Count().IsEqualTo(4);
        }
    }

    [Test]
    public async Task GetPreview_Category_IsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var category = await connection.OpenAsync($"{Door}.Category", cancellationToken);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = category.ObjectId }, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = category.ObjectId });
    }

    [Test]
    public async Task Release_OpenObject_InvalidatesIdentifier(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        await connection.Client.Inspection.ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = [wall.ObjectId] }, cancellationToken);
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.ReadAsync(wall.ObjectId, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = wall.ObjectId });
    }

    [Test]
    public async Task Release_OneOfTwoIdentifiers_PreservesOther(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var releasedWall = await connection.OpenAsync(Wall, cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        await connection.Client.Inspection.ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = [releasedWall.ObjectId] }, cancellationToken);
        var result = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [wall.ObjectId] }, cancellationToken);

        // Assert
        await Assert.That(wall.ObjectId).IsNotEqualTo(releasedWall.ObjectId);
        await Assert.That(result.Objects.Single().Element).IsEqualTo(releasedWall.Element);
    }

    [Test]
    public async Task Read_DeletedElement_IsRejected(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var document = connection.Addin.Revit.Session.ActiveDocument!;

        // Act
        ModelCommands.Delete(connection.Addin.Revit, [document.FindElement(875211)!]);
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.ReadAsync(wall.ObjectId, cancellationToken));

        // Assert
        await Assert.That((error as ObjectDeletedError)?.ObjectIds).IsEquivalentTo([wall.ObjectId]);
    }

    [Test]
    public async Task GetMembers_Wall_ContainsGroupsAndIdentifiersOfParameters(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var result = await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter() }, cancellationToken);
        var parameters = result.Members.Where(static member => member.Kind is MemberKind.Parameter).ToArray();
        var length = parameters.Single(static member => member.Name == "Length");
        var sharedParameter = parameters.Single(static member => member.Name == "Studs at 16\"");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((length.Group, length.BuiltInParameter)).IsEqualTo(("Dimensions", "CURVE_ELEM_LENGTH"));
            await Assert.That((sharedParameter.Group, sharedParameter.BuiltInParameter)).IsEqualTo(("Structural", null));
            await Assert.That(parameters.Select(static member => member.Group!).Distinct()).IsEquivalentTo(["Constraints", "Construction", "Structural", "Dimensions", "Identity Data", "IFC Parameters", "Other"], CollectionOrdering.Matching);
            await Assert.That(result.Members.Where(static member => member.Kind is not MemberKind.Parameter && (member.Group ?? member.BuiltInParameter) is not null)).IsEmpty();
        }
    }

    [Test]
    [Arguments("Parameters", 29)]
    [Arguments("ParametersMap", 29)]
    [Arguments("GetOrderedParameters()", 26)]
    public async Task GetMembers_OpenCollectionOfParameters_ContainsThemInOrderOfElement(string member, int expectedCount, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var collection = await connection.OpenAsync($"{Wall}.{member}", cancellationToken);
        var height = connection.Addin.Revit.Session.ActiveDocument!.Walls[0].Parameters.Single(static parameter => parameter.Identifier is BuiltInParameter.WALL_USER_HEIGHT_PARAM);

        // Act
        var pathsOfWall = await GetParameterPathsAsync(wall.ObjectId);
        var pathsOfCollection = await GetParameterPathsAsync(collection.ObjectId);
        var values = await connection.ReadAsync(collection.ObjectId, cancellationToken, "Parameters[\"WALL_USER_HEIGHT_PARAM\"]");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(pathsOfCollection).Count().IsEqualTo(expectedCount);
            await Assert.That(pathsOfCollection).IsEquivalentTo(pathsOfWall.Intersect(pathsOfCollection), CollectionOrdering.Matching);
            await Assert.That((values[0].Name, values[0].Value?.Text)).IsEqualTo((height.Name, height.ValueText));
        }

        async Task<string[]> GetParameterPathsAsync(string objectId)
        {
            var result = await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = objectId, Filter = new MemberFilter() }, cancellationToken);

            return result.Members.Where(static parameter => parameter.Kind is MemberKind.Parameter).Select(InspectionPath.CreateMemberPath).ToArray();
        }
    }

    [Test]
    public async Task GetMembers_CollectionAfterItsItems_ContainsParameters(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var collection = (CollectionValue)(await connection.ReadAsync(wall.ObjectId, cancellationToken, "Parameters"))[0].Value!;

        // Act
        var countBefore = await CountParametersAsync();
        await connection.Client.Inspection.GetItemsAsync(new GetItemsRequest { ObjectId = collection.ObjectId }, cancellationToken);
        var countAfter = await CountParametersAsync();

        // Assert
        await Assert.That((countBefore, countAfter)).IsEqualTo((0, 29));

        async Task<int> CountParametersAsync()
        {
            var result = await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = collection.ObjectId, Filter = new MemberFilter() }, cancellationToken);

            return result.Members.Count(static member => member.Kind is MemberKind.Parameter);
        }
    }

    [Test]
    public async Task GetMembers_ElementOfList_ContainsParametersAfterItsDescription(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var doors = (CollectionValue)(await connection.ReadAsync(wall.ObjectId, cancellationToken, "FindInserts"))[0].Value!;
        var doorId = (await connection.Client.Inspection.GetItemsAsync(new GetItemsRequest { ObjectId = doors.ObjectId }, cancellationToken)).ObjectIds[0];

        // Act
        var hasParameters = await HasParametersAsync();
        await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [doorId] }, cancellationToken);
        var hasParametersAfterDescription = await HasParametersAsync();

        // Assert
        await Assert.That((hasParameters, hasParametersAfterDescription)).IsEqualTo((false, true));

        async Task<bool> HasParametersAsync()
        {
            var result = await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = doorId, Filter = new MemberFilter() }, cancellationToken);

            return result.Members.Any(static member => member.Kind is MemberKind.Parameter);
        }
    }

    [Test]
    [Arguments(Wall, null)]
    [Arguments($"{Wall}.WallType.GetCompoundStructure().GetLayers()", 3)]
    [Arguments($"{Wall}.Geometry[0]", 1)]
    public async Task Open_Object_ContainsItemCountOfCollection(string path, int? expectedCount, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var openObject = await connection.OpenAsync(path, cancellationToken);

        // Assert
        await Assert.That(openObject.ItemCount).IsEqualTo(expectedCount);
    }

    [Test]
    [Arguments("Rules[\"Overlapping walls\"]")]
    [Arguments("Updaters[\"Door Mark Updater\"]")]
    [Arguments("Services[\"IFCExporterService\"]")]
    public async Task Open_RegisteredObject_ContainsSummary(string path, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var openObject = await connection.OpenAsync(path, cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(openObject.Summary).IsNotNullOrWhiteSpace();
            await Assert.That(wall.Summary).IsNull();
        }
    }

    [Test]
    public async Task GetPreview_SheetAndMaterial_ReturnsViewsAndColor(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var document = connection.Addin.Revit.Session.ActiveDocument!;
        var sheet = await connection.OpenAsync($"{document.GetElements("Sheets")[0].Id}", cancellationToken);
        var material = await connection.OpenAsync($"{document.GetElements("Materials")[0].Id}", cancellationToken);

        // Act
        var sheetPreview = (SheetPreview)await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = sheet.ObjectId }, cancellationToken);
        var materialPreview = (ColorPreview)await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = material.ObjectId }, cancellationToken);
        var viewports = (CollectionValue)(await connection.ReadAsync(sheet.ObjectId, cancellationToken, "GetAllViewports"))[0].Value!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((sheet.PreviewKind, material.PreviewKind)).IsEqualTo((PreviewKind.Sheet, PreviewKind.Color));
            await Assert.That((sheetPreview.WidthMillimeters, sheetPreview.HeightMillimeters)).IsEqualTo((841, 594));
            await Assert.That(sheetPreview.Viewports).IsNotEmpty();
            await Assert.That(sheetPreview.Viewports.Select(static viewport => viewport.Name)).IsEquivalentTo(viewports.FirstItems.Select(static item => item[..item.IndexOf(", ID", StringComparison.Ordinal)]));
            await Assert.That(materialPreview.Color).IsEqualTo("#AA5C46");
        }
    }

    [Test]
    [TestExecutor<HeadlessTestExecutor>]
    [Arguments(null, null, 32, 32)]
    [Arguments(556, 316, 32, 32)]
    [Arguments(100, 16, 16, 16)]
    public async Task GetPreview_Image_ReturnsPixelsWithinLimits(int? maxWidth, int? maxHeight, int expectedWidth, int expectedHeight, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var button = await connection.OpenAsync("""Ribbon["Architecture"]["Build"]["Wall"]""", cancellationToken);
        var image = (ImageValue)(await connection.ReadAsync(button.ObjectId, cancellationToken, "LargeImage"))[0].Value!;

        // Act
        var preview = (ImagePreview)await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = image.ObjectId, MaxWidthPixels = maxWidth, MaxHeightPixels = maxHeight }, cancellationToken);

        // Assert
        using var content = new MemoryStream(preview.Content);
        using var bitmap = new Bitmap(content);

        using (Assert.Multiple())
        {
            await Assert.That((image.WidthPixels, image.HeightPixels)).IsEqualTo((32, 32));
            await Assert.That(preview.MediaType).IsEqualTo("image/png");
            await Assert.That(bitmap.PixelSize).IsEqualTo(new PixelSize(expectedWidth, expectedHeight));
        }
    }

    [Test]
    public async Task Open_SelectionOfPerson_ReturnsSelectedWalls(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var walls = connection.Addin.Revit.Session.ActiveDocument!.Walls.Take(2).ToArray();
        connection.Addin.Selection.Select(walls);

        // Act
        var selection = await connection.OpenAsync("Selection", cancellationToken);
        var items = await connection.Client.Inspection.GetItemsAsync(new GetItemsRequest { ObjectId = selection.ObjectId }, cancellationToken);
        var result = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = items.ObjectIds }, cancellationToken);

        // Assert
        await Assert.That(result.Objects.Select(static item => item.Path)).IsEquivalentTo(walls.Select(static wall => $"{wall.Id}"), CollectionOrdering.Matching);
    }

    [Test]
    public async Task Open_SelectionOfLinkedDocument_NamesMissingPart(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var linkedDocument = connection.Addin.Revit.Run(() => connection.Addin.Revit.Session.ActiveDocument!.GetLinkedDocument(connection.Addin.Revit.Session.ActiveDocument.GetElements("RVT Links")[0]));

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Inspection.OpenAsync(new OpenObjectRequest { Path = "Selection", DocumentId = linkedDocument.Id }, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = "Selection" });
    }

    [Test]
    public async Task Open_ElementOfLinkedDocument_ReturnsPathThroughLink(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var link = connection.Addin.Revit.Session.ActiveDocument!.GetElements("RVT Links")[0];
        var linkedDocument = await connection.OpenAsync($"{link.Id}.GetLinkDocument()", cancellationToken);

        // Act
        var linkedWall = await connection.OpenAsync($"{linkedDocument.Path}.{Wall}", cancellationToken);
        var linkedType = await connection.OpenAsync($"{linkedWall.Path}.WallType", cancellationToken);
        var sameWall = await connection.Client.Inspection.OpenAsync(new OpenObjectRequest { Path = Wall, DocumentId = linkedWall.Element!.DocumentId }, cancellationToken);
        var pathWithDocument = await connection.Client.Inspection.OpenAsync(new OpenObjectRequest { Path = linkedWall.Path, DocumentId = linkedWall.Element.DocumentId }, cancellationToken);
        var readWall = await connection.ReadAsync(linkedDocument.ObjectId, cancellationToken, Wall);
        var hostWall = await connection.OpenAsync(Wall, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(linkedDocument.Path).IsEqualTo($"{link.Id}.GetLinkDocument()");
            await Assert.That(linkedWall.Path).IsEqualTo($"{link.Id}.GetLinkDocument().{Wall}");
            await Assert.That(linkedType.Path).StartsWith($"{link.Id}.GetLinkDocument().");
            await Assert.That(sameWall.Path).IsEqualTo(linkedWall.Path);
            await Assert.That(pathWithDocument.Element).IsEqualTo(linkedWall.Element);
            await Assert.That(readWall[0].Value).IsTypeOf<ObjectValue>();
            await Assert.That(hostWall.Element!.DocumentId).IsNotEqualTo(linkedWall.Element.DocumentId);
        }
    }

    [Test]
    public async Task Evaluate_LongText_ReturnsStartAndFullLength(CancellationToken cancellationToken)
    {
        // Arrange
        const int length = 2000;
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        await connection.Client.Editing.WriteAsync(new WriteMembersRequest { Changes = [new MemberChange { ObjectId = wall.ObjectId, MemberPath = "Parameters[\"Comments\"]", Value = new string('a', length) }], MaxItemCount = 0, MaxTextLength = 0 }, cancellationToken);
        var comments = await connection.OpenAsync($"{Wall}.Parameters[\"Comments\"]", cancellationToken);

        // Act
        var member = await connection.Client.Inspection.EvaluateAsync(new EvaluateMemberRequest { ObjectId = comments.ObjectId, MemberName = "AsString", Arguments = [], IsInTransaction = false, MaxItemCount = 3, MaxTextLength = 1000 }, cancellationToken);

        // Assert
        await Assert.That(member.Value).IsEqualTo(new TextValue { Text = new string('a', 1000), Length = length });
    }

    [Test]
    public async Task Read_ObjectOfClosedLink_IsRejected(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var link = connection.Addin.Revit.Session.ActiveDocument!.GetElements("RVT Links")[0];
        var linkedWall = await connection.OpenAsync($"{link.Id}.GetLinkDocument().{Wall}", cancellationToken);

        // Act
        connection.Addin.Revit.CloseDocument(connection.Addin.Revit.Session.ActiveDocument!);
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.ReadAsync(linkedWall.ObjectId, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new DocumentClosedError());
    }

    private static Task<InspectedMember> EvaluateAsync(EmulatedConnection connection, InspectedObject inspectedObject, string memberName, string[] arguments, CancellationToken cancellationToken)
    {
        return connection.Client.Inspection.EvaluateAsync(new EvaluateMemberRequest { ObjectId = inspectedObject.ObjectId, MemberName = memberName, Arguments = arguments, IsInTransaction = false, MaxItemCount = 3, MaxTextLength = 1000 }, cancellationToken);
    }

    private static MemberDelay CreateDelay(int minimum, int maximum)
    {
        return new MemberDelay { Minimum = TimeSpan.FromMilliseconds(minimum), Maximum = TimeSpan.FromMilliseconds(maximum) };
    }

    private static XYZ GetOrientation(SampleWall wall)
    {
        return ((Wall)wall.Object).Orientation;
    }

    /// <summary>
    ///     Represents a clock that advances only by the delays, therefore the speed of the computer doesn't change the result.
    /// </summary>
    private sealed class DelayClock : FakeTimeProvider
    {
        /// <inheritdoc />
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = base.CreateTimer(callback, state, dueTime, period);
            Advance(dueTime == Timeout.InfiniteTimeSpan ? TimeSpan.Zero : dueTime);

            return timer;
        }
    }

    /// <summary>
    ///     Represents an emulated Revit in which some members are slow and the other ones are fast.
    /// </summary>
    private sealed record SlowMembers(TimeSpan Duration, params string[] Names) : MemberDelay
    {
        /// <inheritdoc />
        public override TimeSpan GetNext(string memberName)
        {
            return Names.Contains(memberName) ? Duration : TimeSpan.Zero;
        }
    }
}
