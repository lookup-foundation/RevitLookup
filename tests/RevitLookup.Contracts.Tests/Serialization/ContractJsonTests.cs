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

using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Contracts.Serialization;

namespace RevitLookup.Contracts.Tests.Serialization;

internal sealed class ContractJsonTests
{
    [Test]
    [MethodDataSource(typeof(ContractSamples), nameof(ContractSamples.Messages))]
    public async Task Serialize_Message_MatchesJsonInBothDirections(object contract, string json)
    {
        await AssertRoundTripAsync(contract, contract.GetType(), json);
    }

    [Test]
    [MethodDataSource(typeof(ContractSamples), nameof(ContractSamples.Previews))]
    public async Task Serialize_Preview_MatchesJsonInBothDirections(ObjectPreview contract, string json)
    {
        await AssertRoundTripAsync(contract, typeof(ObjectPreview), json);
    }

    [Test]
    [MethodDataSource(typeof(ContractSamples), nameof(ContractSamples.Outputs))]
    public async Task Serialize_ScriptOutput_MatchesJsonInBothDirections(ScriptOutput contract, string json)
    {
        await AssertRoundTripAsync(contract, typeof(ScriptOutput), json);
    }

    [Test]
    [MethodDataSource(typeof(ContractSamples), nameof(ContractSamples.Values))]
    public async Task Serialize_Value_MatchesJsonInBothDirections(InspectedValue contract, string json)
    {
        await AssertRoundTripAsync(contract, typeof(InspectedValue), json);
    }

    [Test]
    public async Task Samples_AllTypes_CoverTheContracts()
    {
        // Arrange
        var baseTypes = new[] { typeof(ObjectPreview), typeof(ScriptOutput), typeof(InspectedValue) };

        var messageTypes = typeof(ContractJsonContext).GetCustomAttributesData()
            .Where(attribute => attribute.AttributeType == typeof(JsonSerializableAttribute))
            .Select(attribute => (Type)attribute.ConstructorArguments[0].Value!)
            .Except(baseTypes);

        var derivedTypes = baseTypes
            .SelectMany(type => type.GetCustomAttributes<JsonDerivedTypeAttribute>())
            .Select(attribute => attribute.DerivedType);

        // Act
        var sampleTypes = ContractSamples.Messages().Select(sample => sample.Contract)
            .Concat(ContractSamples.Previews().Select(sample => sample.Contract))
            .Concat(ContractSamples.Outputs().Select(sample => sample.Contract))
            .Concat(ContractSamples.Values().Select(sample => sample.Contract))
            .Select(contract => contract.GetType())
            .Distinct();

        // Assert
        await Assert.That(sampleTypes).IsEquivalentTo(messageTypes.Concat(derivedTypes));
    }

    [Test]
    [Arguments("""{"kind":"hologram","projector":{"kind":"text","text":"nested"},"text":"Tower"}""")]
    [Arguments("""{"projector":3,"text":"Tower"}""")]
    public async Task Deserialize_ValueOfUnknownKind_PreservesText(string json)
    {
        // Act
        var value = JsonSerializer.Deserialize(json, ContractJsonContext.Default.InspectedValue);

        // Assert
        await Assert.That(value).IsEqualTo(new UnknownValue { Text = "Tower" });
    }

    [Test]
    [Arguments("""{"kind":"hologram","projector":{"kind":"color","color":"#AA5C46"},"color":"#AA5C46"}""")]
    [Arguments("""{"projector":3}""")]
    public async Task Deserialize_PreviewOfUnknownKind_ReturnsUnknownPreview(string json)
    {
        // Act
        var preview = JsonSerializer.Deserialize(json, ContractJsonContext.Default.ObjectPreview);

        // Assert
        await Assert.That(preview).IsEqualTo(new UnknownPreview());
    }

    [Test]
    [Arguments("""{"kind":"hologram","projector":{"kind":"text","text":"nested"},"text":"Tower"}""")]
    [Arguments("""{"projector":3}""")]
    public async Task Deserialize_OutputOfUnknownKind_ReturnsUnknownOutput(string json)
    {
        // Act
        var output = JsonSerializer.Deserialize(json, ContractJsonContext.Default.ScriptOutput);

        // Assert
        await Assert.That(output).IsEqualTo(new UnknownOutput());
    }

    [Test]
    public async Task Deserialize_UnknownNameOfEnumeration_ReturnsUnknownFutureValue()
    {
        // Act
        var member = JsonSerializer.Deserialize("""{"kind":"indexer","name":"Item","declaringType":"T","returnType":"T","canWrite":false,"state":"paused"}""", ContractJsonContext.Default.InspectedMember)!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.Kind).IsEqualTo(MemberKind.UnknownFutureValue);
            await Assert.That(member.State).IsEqualTo(MemberState.UnknownFutureValue);
        }
    }

    [Test]
    [Arguments("""{"grouping":1}""")]
    [Arguments("""{"grouping":null}""")]
    [Arguments("{}")]
    public async Task Deserialize_InvalidRequest_Throws(string json)
    {
        await Assert.That(() => JsonSerializer.Deserialize(json, ContractJsonContext.Default.GetRootsRequest)).Throws<JsonException>();
    }

    private static async Task AssertRoundTripAsync(object contract, Type type, string json)
    {
        // Act
        var serialized = JsonSerializer.Serialize(contract, type, ContractJsonContext.Default);
        var deserialized = JsonSerializer.Deserialize(json, type, ContractJsonContext.Default);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(serialized).IsEqualTo(json);
            await Assert.That(deserialized!.GetType()).IsEqualTo(contract.GetType());
            await Assert.That(JsonSerializer.Serialize(deserialized, type, ContractJsonContext.Default)).IsEqualTo(json);
        }
    }
}
