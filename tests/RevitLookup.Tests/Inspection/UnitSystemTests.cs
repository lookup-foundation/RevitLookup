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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Tests.Inspection.Model;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Tests.Inspection;

internal sealed class UnitSystemTests : IDisposable
{
    private readonly InspectionClient _client = new(new DescriptorMapBuilder()
        .Add<SampleWallType>(static wallType => new SampleWallTypeDescriptor(wallType))
        .Build());

    public UnitSystemTests()
    {
        var wall = _client.Document.Add(new SampleWall { Id = 42 });
        wall.OrderedParameters.Add(new SampleParameter("Length", static () => new SampleLength(10)));
        _client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.5) } });
        _client.Model.PathStarts["Height"] = new SampleLength(10);
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    [Arguments(UnitSystem.Project, "3048 mm")]
    [Arguments(UnitSystem.Metric, "3048 mm")]
    [Arguments(UnitSystem.Imperial, "10 ft")]
    public async Task Read_ParameterAndMemberWithUnit_HaveTheUnitsOfTheRequest(UnitSystem units, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);
        var height = await _client.OpenAsync("Height", cancellationToken);

        // Act
        var parameters = await _client.SendAsync(inspection => inspection.ReadAsync(InspectionClient.CreateReadRequest([wall.ObjectId], ["Parameters[\"Length\"]"]) with { Units = units }, cancellationToken));
        var members = await _client.SendAsync(inspection => inspection.ReadAsync(InspectionClient.CreateReadRequest([height.ObjectId], ["Feet"]) with { Units = units }, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(parameters.Objects[0].Members[0].Value!.Text).IsEqualTo(expectedText);
            await Assert.That(members.Objects[0].Members[0].Value!.Text).IsEqualTo(expectedText);
        }
    }

    [Test]
    public async Task Read_ParameterOfCollection_HasTheUnitsOfTheRequest(CancellationToken cancellationToken)
    {
        // Arrange
        var collection = await _client.OpenAsync("42.ParameterSet", cancellationToken);
        var request = InspectionClient.CreateReadRequest([collection.ObjectId], ["Parameters[\"Length\"]"]) with { Units = UnitSystem.Imperial };

        // Act
        var result = await _client.SendAsync(inspection => inspection.ReadAsync(request, cancellationToken));

        // Assert
        await Assert.That(result.Objects[0].Members[0].Value!.Text).IsEqualTo("10 ft");
    }

    [Test]
    public async Task Evaluate_MemberWithUnit_HasTheUnitsOfTheRequest(CancellationToken cancellationToken)
    {
        // Arrange
        var height = await _client.OpenAsync("Height", cancellationToken);
        var request = new EvaluateMemberRequest { ObjectId = height.ObjectId, MemberName = "Feet", Arguments = [], IsInTransaction = false, MaxItemCount = 3, MaxTextLength = 20, Units = UnitSystem.Imperial };

        // Act
        var member = await _client.SendAsync(inspection => inspection.EvaluateAsync(request, cancellationToken));

        // Assert
        await Assert.That(member.Value!.Text).IsEqualTo("10 ft");
    }

    [Test]
    public async Task GetPreview_Layers_HaveTheUnitsOfTheRequest(CancellationToken cancellationToken)
    {
        // Arrange
        var wallType = await _client.OpenAsync("7", cancellationToken);

        // Act
        var preview = await _client.SendAsync(inspection => inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = wallType.ObjectId, Units = UnitSystem.Imperial }, cancellationToken));

        // Assert
        var structure = (CompoundStructurePreview)preview;
        using (Assert.Multiple())
        {
            await Assert.That(structure.Layers[0].Width.Text).IsEqualTo("0.5 ft");
            await Assert.That(structure.Layers[0].WidthMillimeters).IsEqualTo(152.4);
            await Assert.That(structure.Width.Text).IsEqualTo("0.5 ft");
        }
    }

    [Test]
    public async Task Convert_NumberOfElement_ReceivesItsDocument(CancellationToken cancellationToken)
    {
        // Act
        var result = await ConvertAsync("42", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Length.Text).IsEqualTo("2 ft");
            await Assert.That(result.Angle.Text).IsEqualTo("d:1");
        }
    }

    [Test]
    public async Task Convert_NumberWithoutOpenDocument_ReceivesNoDocument(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Model.CloseDocument(_client.Document);

        // Act
        var result = await ConvertAsync("Height", cancellationToken);

        // Assert
        await Assert.That(result.Angle.Text).IsEqualTo("No document");
    }

    private async Task<ConvertNumberResult> ConvertAsync(string path, CancellationToken cancellationToken)
    {
        var inspectedObject = await _client.OpenAsync(path, cancellationToken);

        return await _client.SendAsync(inspection => inspection.ConvertAsync(new ConvertNumberRequest { ObjectId = inspectedObject.ObjectId, Value = 2, Units = UnitSystem.Imperial }, cancellationToken));
    }
}
