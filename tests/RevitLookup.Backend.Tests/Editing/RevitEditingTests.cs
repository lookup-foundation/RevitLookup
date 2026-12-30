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

using RevitLookup.Backend.Tests.Inspection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Backend.Tests.Editing;

internal sealed class RevitEditingTests : IDisposable
{
    private const string Comments = "Parameters[\"Comments\"]";

    private readonly InspectionClient _client = new();
    private readonly SampleWall[] _walls;

    public RevitEditingTests()
    {
        _walls = Enumerable.Range(1, 10).Select(number => _client.Document.Add(CreateWall(number))).ToArray();
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task Write_TenObjects_RunsOneTransaction(CancellationToken cancellationToken)
    {
        // Arrange
        var objectIds = await OpenAsync(cancellationToken, "1", "2", "3", "4", "5", "6", "7", "8", "9", "10");
        _client.Model.Warnings = ["The walls overlap."];

        // Act
        var result = await WriteAsync(objectIds.Select(static objectId => (objectId, Comments, "Checked")), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Objects.Select(static members => members.ObjectId)).IsEquivalentTo(objectIds);
            await Assert.That(result.Objects.Select(static members => members.Members.Single().Value!.Text)).ContainsOnly(static text => text == "Checked");
            await Assert.That(result.Warnings).IsEquivalentTo(["The walls overlap."]);
            await Assert.That(_client.Model.TransactionNames).IsEquivalentTo(["Edit Comments"]);
            await Assert.That(_client.Model.Transactions).IsEquivalentTo([(_client.Document, true)]);
        }
    }

    [Test]
    public async Task Write_ParameterAndProperties_ReturnsEachMember(CancellationToken cancellationToken)
    {
        // Arrange
        _walls[0].WallType = _client.Document.Add(new SampleWallType { Id = 50, Name = "Brick" });
        var objectIds = await OpenAsync(cancellationToken, "1");

        // Act
        var result = await WriteAsync([(objectIds[0], Comments, "Checked"), (objectIds[0], "ConstructionDay", "Friday"), (objectIds[0], "WallType.Name", "Concrete")], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Objects.Single().Members.Select(static member => member.Value!.Text)).IsEquivalentTo(["Checked", "Friday", "Concrete"]);
            await Assert.That(_walls[0].ConstructionDay).IsEqualTo(DayOfWeek.Friday);
            await Assert.That(_walls[0].WallType!.Name).IsEqualTo("Concrete");
        }
    }

    [Test]
    [Arguments(Comments, "", "The value is missing.")]
    [Arguments(Comments, " ", "\" \" is not a valid value of \"Comments\".")]
    [Arguments("Parameters[\"Length\"]", "10", "\"Length\" is read-only.")]
    [Arguments("ConstructionDay", "Someday", "\"Someday\" is not a valid value of \"ConstructionDay\".")]
    [Arguments("Height", "3,28", "\"3,28\" is not a valid value of \"Height\".")]
    [Arguments("LayerCount", "0", "The wall requires a layer.")]
    [Arguments("Material", "Brick", "\"Material\" is read-only.")]
    public async Task Write_InvalidValueOfOneObject_ChangesNothing(string path, string value, string expectedMessage, CancellationToken cancellationToken)
    {
        // Arrange
        var objectIds = await OpenAsync(cancellationToken, "1", "2");

        // Act
        var error = await FailAsync(() => WriteAsync([(objectIds[0], Comments, "Checked"), (objectIds[1], path, value)], cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(((RevitRejectedError)error).Messages).IsEquivalentTo([expectedMessage]);
            await Assert.That(_walls[0].OrderedParameters[0].Text).IsEqualTo("Wall 1");
            await Assert.That(_client.Model.Transactions).DoesNotContain((_client.Document, true));
        }
    }

    [Test]
    public async Task Write_RejectedTransaction_FailsWithTheMessagesOfRevit(CancellationToken cancellationToken)
    {
        // Arrange
        var objectIds = await OpenAsync(cancellationToken, "1", "2");
        _client.Model.RejectionMessages = ["The wall belongs to another person."];

        // Act
        var error = await FailAsync(() => WriteAsync(objectIds.Select(static objectId => (objectId, Comments, "Checked")), cancellationToken));

        // Assert
        await Assert.That(((RevitRejectedError)error).Messages).IsEquivalentTo(["The wall belongs to another person."]);
        await Assert.That(_walls.Select(static wall => wall.OrderedParameters[0].Text)).DoesNotContain("Checked");
    }

    [Test]
    public async Task Write_ObjectsOfTwoDocuments_ChangesNothing(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Model.OpenDocument("d:2").Add(CreateWall(1));
        var otherWall = await _client.OpenAsync("1", cancellationToken, "d:2");
        var objectIds = await OpenAsync(cancellationToken, "1");

        // Act
        var error = await FailAsync(() => WriteAsync([(objectIds[0], Comments, "Checked"), (otherWall.ObjectId, Comments, "Checked")], cancellationToken));

        // Assert
        await Assert.That(((RevitRejectedError)error).Messages).IsEquivalentTo(["The objects belong to different documents. Change the objects of one document at a time."]);
        await Assert.That(_client.Model.Transactions).IsEmpty();
    }

    [Test]
    [Arguments("Parameters[\"Color\"]", "[\"Color\"]")]
    [Arguments("Color", "Color")]
    [Arguments("WallType.Name", "WallType")]
    public async Task Write_MissingMember_FailsWithItsName(string path, string expectedPart, CancellationToken cancellationToken)
    {
        // Arrange
        var objectIds = await OpenAsync(cancellationToken, "1");

        // Act
        var error = await FailAsync(() => WriteAsync([(objectIds[0], path, "Red")], cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = expectedPart });
    }

    [Test]
    public async Task Write_DeletedElement_ChangesNothing(CancellationToken cancellationToken)
    {
        // Arrange
        var objectIds = await OpenAsync(cancellationToken, "1", "2");
        _client.Document.Elements.Remove(2);

        // Act
        var error = await FailAsync(() => WriteAsync(objectIds.Select(static objectId => (objectId, Comments, "Checked")), cancellationToken));

        // Assert
        await Assert.That(error).IsTypeOf<ObjectDeletedError>();
        await Assert.That(_walls[0].OrderedParameters[0].Text).IsEqualTo("Wall 1");
    }

    [Test]
    public async Task Write_Transaction_CompletesTheRequestInTheSamePortion(CancellationToken cancellationToken)
    {
        // Arrange
        var objectIds = await OpenAsync(cancellationToken, "1", "2");
        var response = _client.Editing.WriteAsync(CreateRequest(objectIds.Select(static objectId => (objectId, Comments, "Checked"))), cancellationToken);

        // Act
        while (_client.Model.Transactions.Count == 0 && _client.RevitThread.RunIdle())
        {
        }

        // Assert
        await Assert.That(_client.RevitThread.HasPostedAction).IsFalse().Because("a dialog between two portions repeats the request with its transaction");
        await response;
    }

    [Test]
    public async Task Delete_SeveralElements_CountsTheDependentOnes(CancellationToken cancellationToken)
    {
        // Arrange
        _walls[0].Dependents.AddRange([_walls[1], _walls[8], _walls[9]]);
        var objectIds = await OpenAsync(cancellationToken, "1", "2", "3");

        // Act
        var result = await DeleteAsync(objectIds, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.DeletedCount).IsEqualTo(5);
            await Assert.That(_client.Document.Elements.Keys).IsEquivalentTo([4L, 5L, 6L, 7L, 8L]);
            await Assert.That(_client.Model.TransactionNames).IsEquivalentTo(["Delete Selection"]);
        }
    }

    [Test]
    public async Task Delete_OneElement_NamesItInTheTransaction(CancellationToken cancellationToken)
    {
        // Arrange
        var objectIds = await OpenAsync(cancellationToken, "4");

        // Act
        await DeleteAsync(objectIds, cancellationToken);

        // Assert
        await Assert.That(_client.Model.TransactionNames).IsEquivalentTo(["Delete Wall 4"]);
    }

    [Test]
    public async Task Delete_ElementThatRevitRequires_DeletesNothing(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.ActiveView = _client.Document.Add(new SampleView { Id = 60, Name = "Level 1" });
        var objectIds = await OpenAsync(cancellationToken, "1", "60");

        // Act
        var error = await FailAsync(() => DeleteAsync(objectIds, cancellationToken));

        // Assert
        await Assert.That(((RevitRejectedError)error).Messages).IsEquivalentTo(["ElementId cannot be deleted."]);
        await Assert.That(_client.Document.Elements).Count().IsEqualTo(11);
    }

    [Test]
    public async Task Delete_ObjectThatIsNotAnElement_DeletesNothing(CancellationToken cancellationToken)
    {
        // Arrange
        var objectIds = await OpenAsync(cancellationToken, "1", "Document");

        // Act
        var error = await FailAsync(() => DeleteAsync(objectIds, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = objectIds[1] });
        await Assert.That(_client.Document.Elements).Count().IsEqualTo(10);
    }

    private static SampleWall CreateWall(int number)
    {
        var wall = new SampleWall { Id = number, Name = $"Wall {number}" };
        wall.OrderedParameters.Add(new SampleParameter("Comments", static () => string.Empty) { Text = $"Wall {number}", BuiltInParameter = "ALL_MODEL_INSTANCE_COMMENTS" });
        wall.OrderedParameters.Add(new SampleParameter("Length", static () => new SampleLength(10)) { BuiltInParameter = "CURVE_ELEM_LENGTH" });

        return wall;
    }

    private static WriteMembersRequest CreateRequest(IEnumerable<(string ObjectId, string Path, string Value)> changes)
    {
        return new WriteMembersRequest
        {
            Changes = [..changes.Select(static change => new MemberChange { ObjectId = change.ObjectId, MemberPath = change.Path, Value = change.Value })],
            MaxItemCount = 3,
            MaxTextLength = 1000
        };
    }

    private async Task<string[]> OpenAsync(CancellationToken cancellationToken, params string[] paths)
    {
        var objectIds = new List<string>();

        foreach (var path in paths)
        {
            var description = await _client.OpenAsync(path, cancellationToken);
            objectIds.Add(description.ObjectId);
        }

        return [..objectIds];
    }

    private Task<WriteMembersResult> WriteAsync(IEnumerable<(string ObjectId, string Path, string Value)> changes, CancellationToken cancellationToken)
    {
        return _client.CompleteAsync(_client.Editing.WriteAsync(CreateRequest(changes), cancellationToken));
    }

    private Task<DeleteElementsResult> DeleteAsync(IReadOnlyList<string> objectIds, CancellationToken cancellationToken)
    {
        return _client.CompleteAsync(_client.Editing.DeleteAsync(new DeleteElementsRequest { ObjectIds = objectIds }, cancellationToken));
    }

    private static async Task<ContractError> FailAsync(Func<Task> request)
    {
        var exception = await Assert.That(request).Throws<ContractException>();

        return exception!.Error;
    }
}
