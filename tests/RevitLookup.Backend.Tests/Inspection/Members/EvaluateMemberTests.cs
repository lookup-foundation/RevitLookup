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
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection.Members;

internal sealed class EvaluateMemberTests : IDisposable
{
    private readonly InspectionClient _client = new();
    private readonly SampleWall _wall;

    public EvaluateMemberTests()
    {
        _wall = _client.Document.Add(new SampleWall { Id = 42, Name = "Partition" });
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task Evaluate_DeferredMethod_CallsItOnce(CancellationToken cancellationToken)
    {
        // Act
        var member = await EvaluateAsync("Demolish", [], isInTransaction: false, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.State).IsEqualTo(MemberState.Evaluated);
            await Assert.That(member.Value).IsTypeOf<VoidValue>();
            await Assert.That(_wall.DemolishCount).IsEqualTo(1);
            await Assert.That(_client.Model.Transactions).IsEmpty();
        }
    }

    [Test]
    public async Task Evaluate_MethodWithArguments_ReturnsItsTimeAndMemory(CancellationToken cancellationToken)
    {
        // Arrange
        const int methodBytes = 1_000_000;

        _wall.Repairing = () =>
        {
            GC.KeepAlive(new byte[methodBytes]);
            _client.TimeProvider.Advance(TimeSpan.FromMilliseconds(25));
        };

        var wall = await _client.OpenAsync("42", cancellationToken);
        var request = new EvaluateMemberRequest { ObjectId = wall.ObjectId, MemberName = "DescribeRepair", Arguments = ["true", "Friday"], IsInTransaction = false, MaxItemCount = 3, MaxTextLength = 1000 };

        // The result excludes the memory that the thread allocated before the call
        GC.KeepAlive(new byte[2 * methodBytes]);

        // Act
        var member = await _client.SendAsync(inspection => inspection.EvaluateAsync(request, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.Value).IsEqualTo(new TextValue { Text = "Urgent, Friday" });
            await Assert.That(member.ComputationMilliseconds).IsEqualTo(25);
            await Assert.That(member.AllocatedBytes!.Value).IsBetween(methodBytes, 2 * methodBytes);
        }
    }

    [Test]
    public async Task Evaluate_InTransaction_CommitsTheDocumentOfTheObject(CancellationToken cancellationToken)
    {
        // Arrange
        var link = _client.Model.OpenDocument("d:2");
        link.Add(new SampleWall { Id = 5 });
        var description = await _client.OpenAsync("5", cancellationToken, "d:2");
        var request = new EvaluateMemberRequest { ObjectId = description.ObjectId, MemberName = "FlippedSide", Arguments = [], IsInTransaction = true, MaxItemCount = 3, MaxTextLength = 1000 };

        // Act
        var member = await _client.SendAsync(inspection => inspection.EvaluateAsync(request, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.Value).IsEqualTo(new TextValue { Text = "Flipped 1 times" });
            await Assert.That(_client.Model.Transactions).IsEquivalentTo([(link, true)]);
        }
    }

    [Test]
    public async Task Evaluate_FailedMemberInTransaction_RollsBack(CancellationToken cancellationToken)
    {
        // Act
        var member = await EvaluateAsync("Material", [], isInTransaction: true, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.State).IsEqualTo(MemberState.Failed);
            await Assert.That(_client.Model.Transactions).IsEquivalentTo([(_client.Document, false)]);
        }
    }

    [Test]
    public async Task Evaluate_RejectedTransaction_FailsWithTheMessagesOfRevit(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Model.RejectionMessages = ["The wall is too short."];

        // Act
        var exception = await Assert.That(async () => await EvaluateAsync("Demolish", [], isInTransaction: true, cancellationToken)).Throws<ContractException>();

        // Assert
        await Assert.That(((RevitRejectedError)exception!.Error).Messages).IsEquivalentTo(["The wall is too short."]);
    }

    [Test]
    [Arguments("42", "Element Partition")]
    [Arguments("North", "Text North")]
    public async Task Evaluate_Overloads_SelectsTheOneThatAcceptsTheArgument(string argument, string expectedText, CancellationToken cancellationToken)
    {
        // Act
        var member = await EvaluateAsync("FindNeighbor", [argument], isInTransaction: false, cancellationToken);

        // Assert
        await Assert.That(member.Value).IsEqualTo(new TextValue { Text = expectedText });
    }

    [Test]
    public async Task Evaluate_EmptyDocumentArgument_ReceivesTheDocumentOfTheObject(CancellationToken cancellationToken)
    {
        // Act
        var member = await EvaluateAsync("DescribeSchedule", [string.Empty, "Friday"], isInTransaction: false, cancellationToken);

        // Assert
        await Assert.That(member.Value).IsEqualTo(new TextValue { Text = "d:1 Friday" });
    }

    [Test]
    [Arguments(new[] { "null", "3.28", "Friday" }, "no note, 3.28, Friday")]
    [Arguments(new[] { "", "null", "Monday" }, ", no height, Monday")]
    public async Task Evaluate_OptionalArguments_AcceptsTextsOfDefaultValues(string[] arguments, string expectedText, CancellationToken cancellationToken)
    {
        // Act
        var member = await EvaluateAsync("DescribeInspection", arguments, isInTransaction: false, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.Parameters!.Select(static parameter => parameter.DefaultValue!)).IsEquivalentTo(["null", "3.28", "Friday"], CollectionOrdering.Matching);
            await Assert.That(member.Value).IsEqualTo(new TextValue { Text = expectedText });
        }
    }

    [Test]
    [Arguments("42, 42", "Monday, Friday", "Partition: Monday, Friday")]
    [Arguments("", "Monday", ": Monday")]
    public async Task Evaluate_CollectionArguments_ReceivesTheItems(string neighbors, string days, string expectedText, CancellationToken cancellationToken)
    {
        // Act
        var member = await EvaluateAsync("DescribeVisits", [neighbors, days], isInTransaction: false, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.Parameters!.Select(static parameter => parameter.Options?[0])).IsEquivalentTo([null, "Sunday"], CollectionOrdering.Matching);
            await Assert.That(member.Value).IsEqualTo(new TextValue { Text = expectedText });
        }
    }

    [Test]
    [Arguments("42", "System.String", "Text 42")]
    [Arguments("42", "RevitLookup.Backend.Tests.Inspection.Model.SampleElement", "Element Partition")]
    public async Task Evaluate_ParameterTypes_CallsTheirOverload(string argument, string parameterType, string expectedText, CancellationToken cancellationToken)
    {
        // Act
        var member = await EvaluateAsync("FindNeighbor", [argument], isInTransaction: false, cancellationToken, [parameterType]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.Parameters!.Select(static parameter => parameter.Type)).IsEquivalentTo([parameterType]);
            await Assert.That(member.Value).IsEqualTo(new TextValue { Text = expectedText });
        }
    }

    [Test]
    [Arguments("System.String", "By name")]
    [Arguments("RevitLookup.Backend.Tests.Inspection.Model.SampleElement", "By element")]
    public async Task Evaluate_OverloadsOfDescriptor_ReadsTheOneWithTheTypes(string parameterType, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        using var client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleWall>(static _ => new ConfiguredDescriptor(static configuration =>
            {
                configuration.Member("FindNeighbor").When(static parameters => parameters[0].ParameterType == typeof(string)).Resolve(static () => "By name");
                configuration.Member("FindNeighbor").When(static parameters => parameters[0].ParameterType == typeof(SampleElement)).Resolve(static () => "By element");
            }))
            .Build());

        client.Document.Add(new SampleWall { Id = 42 });
        var wall = await client.OpenAsync("42", cancellationToken);
        var request = new EvaluateMemberRequest { ObjectId = wall.ObjectId, MemberName = "FindNeighbor", ParameterTypes = [parameterType], Arguments = [], IsInTransaction = false, MaxItemCount = 3, MaxTextLength = 1000 };

        // Act
        var member = await client.SendAsync(inspection => inspection.EvaluateAsync(request, cancellationToken));

        // Assert
        await Assert.That(member.Value).IsEqualTo(new TextValue { Text = expectedText });
    }

    [Test]
    public async Task Evaluate_ParameterTypesOfNoOverload_FailsWithTheNameOfTheMethod(CancellationToken cancellationToken)
    {
        // Act
        var exception = await Assert.That(async () => await EvaluateAsync("FindNeighbor", ["42"], isInTransaction: false, cancellationToken, ["System.Int32"])).Throws<ContractException>();

        // Assert
        await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = "FindNeighbor" });
    }

    [Test]
    [Arguments("DescribeSchedule", new[] { "" }, "The arguments () do not match the parameters of 'DescribeSchedule'.")]
    [Arguments("Name", new[] { "1" }, "The arguments (1) do not match the parameters of 'Name'.")]
    [Arguments("GetField", new[] { "Mark" }, "Only a C# script can call a generic method.")]
    public async Task Evaluate_WrongArguments_ReturnsTheReason(string memberName, string[] arguments, string expectedMessage, CancellationToken cancellationToken)
    {
        // Act
        var member = await EvaluateAsync(memberName, arguments, isInTransaction: false, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.State).IsEqualTo(MemberState.Failed);
            await Assert.That(member.Exception).IsEqualTo(new MemberExceptionInfo { Type = "System.ArgumentException", Message = expectedMessage });
            await Assert.That(member.Value).IsNull();
        }
    }

    [Test]
    [Arguments("DescribeVisits", new[] { "42, x", "" }, "neighbors", "The document doesn't contain an object of the class SampleElement with the ID x.")]
    [Arguments("DescribeSchedule", new[] { "d:9", "Someday" }, "document", "Revit closed the document. Select another one.")]
    [Arguments("DescribeSchedule", new[] { "", "Someday" }, "day", "Enter the name of a value of DayOfWeek.")]
    [Arguments("DescribeVisits", new[] { "42", "Friday, Someday" }, "days", "Enter the names of the values of DayOfWeek with commas between them.")]
    public async Task Evaluate_WrongArgument_FailsWithItsParameter(string memberName, string[] arguments, string expectedName, string expectedMessage, CancellationToken cancellationToken)
    {
        // Act
        var exception = await Assert.That(async () => await EvaluateAsync(memberName, arguments, isInTransaction: false, cancellationToken)).Throws<ContractException>();

        // Assert
        await Assert.That(exception!.Error).IsEqualTo(new InvalidArgumentError { ParameterName = expectedName, Message = expectedMessage });
    }

    [Test]
    public async Task Evaluate_MethodWithoutItsArguments_RemainsUncalled(CancellationToken cancellationToken)
    {
        // Act
        var member = await EvaluateAsync("DescribeSchedule", [], isInTransaction: false, cancellationToken);

        // Assert
        await Assert.That(member.State).IsEqualTo(MemberState.ArgumentsRequired);
    }

    [Test]
    [Arguments("GetField")]
    [Arguments("ListFields")]
    public async Task Evaluate_GenericMethod_RemainsUncalled(string memberName, CancellationToken cancellationToken)
    {
        // Act
        var member = await EvaluateAsync(memberName, [], isInTransaction: false, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((member.State, member.Exception, member.Value)).IsEqualTo((MemberState.ArgumentsRequired, null, null));
            await Assert.That(member.TypeParameters!).IsEquivalentTo(["TField"]);
        }
    }

    [Test]
    public async Task Evaluate_UnknownMember_FailsWithItsName(CancellationToken cancellationToken)
    {
        // Act
        var exception = await Assert.That(async () => await EvaluateAsync("Color", [], isInTransaction: false, cancellationToken)).Throws<ContractException>();

        // Assert
        await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = "Color" });
    }

    [Test]
    public async Task Evaluate_LongText_ReturnsTheLimitAndTheFullLength(CancellationToken cancellationToken)
    {
        // Arrange
        var name = new string('a', 1500);

        // Act
        var member = await EvaluateAsync("FindNeighbor", [name], isInTransaction: false, cancellationToken);

        // Assert
        var text = $"Text {name}";
        await Assert.That(member.Value).IsEqualTo(new TextValue { Text = text[..1000], Length = text.Length });
    }

    [Test]
    public async Task Evaluate_Collection_ReturnsTheTextsOfTheFirstItems(CancellationToken cancellationToken)
    {
        // Arrange
        var wallType = _client.Document.Add(new SampleWallType { Id = 7 });
        wallType.Layers.AddRange(Enumerable.Range(1, 5).Select(static number => new SampleLayer($"Layer {number}", 0.1)));
        var description = await _client.OpenAsync("7", cancellationToken);
        var request = new EvaluateMemberRequest { ObjectId = description.ObjectId, MemberName = "Layers", Arguments = [], IsInTransaction = false, MaxItemCount = 3, MaxTextLength = 1000 };

        // Act
        var member = await _client.SendAsync(inspection => inspection.EvaluateAsync(request, cancellationToken));

        // Assert
        var layers = (CollectionValue)member.Value!;

        using (Assert.Multiple())
        {
            await Assert.That(layers.ItemCount).IsEqualTo(5);
            await Assert.That(layers.FirstItems).Count().IsEqualTo(3);
        }
    }

    private async Task<InspectedMember> EvaluateAsync(string memberName, IReadOnlyList<string> arguments, bool isInTransaction, CancellationToken cancellationToken, IReadOnlyList<string>? parameterTypes = null)
    {
        var description = await _client.OpenAsync("42", cancellationToken);

        return await _client.SendAsync(inspection => inspection.EvaluateAsync(new EvaluateMemberRequest
        {
            ObjectId = description.ObjectId,
            MemberName = memberName,
            ParameterTypes = parameterTypes,
            Arguments = arguments,
            IsInTransaction = isInTransaction,
            MaxItemCount = 3,
            MaxTextLength = 1000
        }, cancellationToken));
    }
}
