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

using RevitLookup.Backend.Inspection.Identifiers;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Identifiers;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection.Identifiers;

internal sealed class IdentifierServiceTests : IDisposable
{
    private readonly InspectionClient _client = new();
    private readonly IdentifierService<SampleDocument> _identifiers;

    public IdentifierServiceTests()
    {
        _identifiers = new IdentifierService<SampleDocument>(_client.Objects, _client.Identifiers);
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task GetClasses_BlockedRevit_ReturnsNamesWithoutLabels(CancellationToken cancellationToken)
    {
        // Act
        var result = await _identifiers.GetClassesAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Classes.Select(static item => item.Name)).IsEquivalentTo(["BuiltInParameter", "UnitTypeId"], CollectionOrdering.Matching);
            await Assert.That(result.Classes[0].Identifiers).IsEquivalentTo(
            [
                new ApiIdentifier { Name = "INVALID", Value = "-1" },
                new ApiIdentifier { Name = "ALL_MODEL_MARK", Value = "-1001203" },
                new ApiIdentifier { Name = "DOOR_NUMBER", Value = "-1001203" }
            ], CollectionOrdering.Matching);

            await Assert.That(_client.RevitThread.HasPostedAction).IsFalse();
        }
    }

    [Test]
    public async Task Read_RefusedLabel_ReturnsOtherLabels(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Identifiers.Labels["ALL_MODEL_MARK"] = "Mark";
        _client.Identifiers.Labels["DOOR_NUMBER"] = "Mark";

        // Act
        var result = await _client.CompleteAsync(_identifiers.ReadAsync(new ReadIdentifiersRequest { Class = "BuiltInParameter" }, cancellationToken));

        // Assert
        await Assert.That(result.Identifiers.Select(static item => (item.Name, item.Label))).IsEquivalentTo(new[] { ("INVALID", null), ("ALL_MODEL_MARK", "Mark"), ("DOOR_NUMBER", "Mark") }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Read_TypeIds_ReturnsTheirTexts(CancellationToken cancellationToken)
    {
        // Act
        var result = await _client.CompleteAsync(_identifiers.ReadAsync(new ReadIdentifiersRequest { Class = "UnitTypeId" }, cancellationToken));

        // Assert
        await Assert.That(result.Identifiers.Single().Value).IsEqualTo("autodesk.unit.unit:Millimeters");
    }

    [Test]
    public async Task Read_SlowLabels_ReturnsRevitItsThread(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Identifiers.ReadTime = TimeSpan.FromMilliseconds(40);
        var timeSliceCount = 0;

        // Act
        var response = _identifiers.ReadAsync(new ReadIdentifiersRequest { Class = "BuiltInParameter" }, cancellationToken);
        while (_client.RevitThread.RunIdle())
        {
            timeSliceCount++;
        }

        // Assert
        await Assert.That((await response).Identifiers).Count().IsEqualTo(3);
        await Assert.That(timeSliceCount).IsGreaterThanOrEqualTo(3);
    }

    [Test]
    public async Task Read_UnknownClass_ThrowsNotFound(CancellationToken cancellationToken)
    {
        // Act
        var exception = await Assert.That(() => _identifiers.ReadAsync(new ReadIdentifiersRequest { Class = "PostableCommand" }, cancellationToken)).Throws<ContractException>();

        // Assert
        await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = "PostableCommand" });
    }
}
