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

using System.Collections;
using Autodesk.RevitSamples;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Playground.Revit.Tests.Samples;

internal sealed class SampleEntryPointsTests
{
    private const string SamplePath = "Samples[\"Sample 1\"]";

    [Test]
    public async Task GetChildren_Revit_ContainsSamplesAtEnd(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var roots = await connection.Client.Tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, cancellationToken);

        // Act
        var groups = await connection.GetChildrenAsync(roots.Rows[^1], cancellationToken);
        var samples = await connection.GetChildrenAsync(groups[^1], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(groups[^1].Name).IsEqualTo("Samples");
            await Assert.That(samples.Select(static row => row.Name)).IsEquivalentTo(["Sample 1", "Sample 2", "Sample 3"]);
            await Assert.That(samples).All(static row => row.ObjectId is not null);
        }
    }

    [Test]
    public async Task Find_Samples_ReturnsSamplesWithOtherValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        string[] members = [nameof(TextSample.Text), nameof(NumberSample.Integer), nameof(ColorSample.Opaque), nameof(ObjectSample.Date), nameof(CollectionSample.ShortCollection), nameof(FieldSample.PublicProperty)];

        // Act
        var samples = ((IEnumerable)connection.Addin.EntryPoints.Find("Samples")!).Cast<EnumerableSample>().ToArray();

        // Assert
        using (Assert.Multiple())
        {
            foreach (var member in members)
            {
                var values = samples.Select(sample => GetText(typeof(EnumerableSample).GetProperty(member)!.GetValue(sample)));

                await Assert.That(values.Distinct()).Count().IsEqualTo(samples.Length).Because(member);
            }
        }

        static string GetText(object? value)
        {
            return value switch
            {
                Autodesk.Revit.DB.Color color => $"{color.Red} {color.Green} {color.Blue}",
                IEnumerable<string> texts => string.Join('\n', texts),
                _ => $"{value}"
            };
        }
    }

    [Test]
    public async Task Read_SampleAfterClosingOfDocument_ReturnsSameValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var sample = await connection.OpenAsync(SamplePath, cancellationToken);
        var text = (await connection.ReadAsync(sample.ObjectId, cancellationToken, nameof(TextSample.Text)))[0].Value!.Text;

        // Act
        connection.Addin.Revit.CloseDocument(connection.Addin.Revit.Session.ActiveDocument!);
        var member = (await connection.ReadAsync(sample.ObjectId, cancellationToken, nameof(TextSample.Text)))[0];

        // Assert
        await Assert.That((member.State, member.Value?.Text)).IsEqualTo((MemberState.Evaluated, text));
    }

    [Test]
    public async Task Evaluate_GetTextSlowly_TakesOneSecond(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var sample = await connection.OpenAsync(SamplePath, cancellationToken);
        var request = new EvaluateMemberRequest { ObjectId = sample.ObjectId, MemberName = nameof(MethodSample.GetTextSlowly), Arguments = [], IsInTransaction = false, MaxItemCount = 3, MaxTextLength = 200 };

        // Act
        var stateBefore = (await connection.ReadAsync(sample.ObjectId, cancellationToken, nameof(MethodSample.GetTextSlowly)))[0].State;
        var evaluation = connection.Client.Inspection.EvaluateAsync(request, cancellationToken);
        while (!connection.Addin.Revit.Session.IsWaiting)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);
        }

        connection.TimeProvider.Advance(TimeSpan.FromMilliseconds(999));
        var isCompletedBefore = evaluation.IsCompleted;
        connection.TimeProvider.Advance(TimeSpan.FromMilliseconds(1));
        var member = await evaluation;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(stateBefore).IsEqualTo(MemberState.Deferred);
            await Assert.That(isCompletedBefore).IsFalse();
            await Assert.That(member.State).IsEqualTo(MemberState.Evaluated);
        }
    }
}
