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
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Paths;
using RevitLookup.Desktop.Tests.Copying;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Paths;

[TestExecutor<SeparateThreadTestExecutor>]
internal sealed class PathReaderTests
{
    [Test]
    public async Task ReadAsync_CopiedPathsOfEmulatedModel_ReturnsSameValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var walk = await ModelWalk.StartAsync(cancellationToken);
        var differences = new List<string>();
        var pathCount = 0;

        // Act
        await walk.VisitAsync(async rows =>
        {
            // Each call of a static method of a unique identifier returns another one
            foreach (var row in rows.Where(row => row is not MemberRow { Key: { DeclaringType: "System.Guid", Kind: MemberKind.Method } }))
            {
                if (await walk.CopyAsync(CopyFormat.Path, row) is not [var text])
                {
                    continue;
                }

                pathCount++;
                var expected = await DescribeAsync(walk, row, cancellationToken);
                var actual = await OpenAsync(walk, text, row is not MemberRow { Member.Value: not ObjectValue }, cancellationToken);

                if (actual != expected)
                {
                    differences.Add($"{text}: {expected} -> {actual}");
                }
            }
        }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(pathCount).IsGreaterThan(2400);
            await Assert.That(differences).IsEmpty();
        }
    }

    private static async Task<string> DescribeAsync(ModelWalk walk, InspectorRow row, CancellationToken cancellationToken)
    {
        if (row is MemberRow { Member.Value: not ObjectValue } member)
        {
            return member switch
            {
                { CanOpen: false } => $"{member.Key} {member.Path} {member.Text}",
                { Member.Value: ImageValue } => "BitmapImage", // The member shows the size of the image
                { Member.Value: CollectionValue collection } => $"{collection.ItemCount}", // The description of an object doesn't contain the word for its items
                _ => member.Text!
            };
        }

        return (await walk.Inspector.CurrentStep!.DescribeSelectionAsync(includesUnread: true, cancellationToken))[0].Identity.ToString()!;
    }

    private static async Task<string?> OpenAsync(ModelWalk walk, string text, bool isObject, CancellationToken cancellationToken)
    {
        if (!ValuePath.TryParse(text, out var path) || !await walk.PathReader.HasStartAsync(path, cancellationToken))
        {
            return "no path";
        }

        using var openedPath = await walk.PathReader.ReadAsync(path, cancellationToken);
        if (openedPath is null)
        {
            return "no value";
        }

        if (openedPath.Member is { } openedMember)
        {
            var member = (await walk.ObjectReader.ReadAsync(openedPath.Targets[^1].ObjectIds[0], [path.Steps[^1]], cancellationToken))[0];

            return $"{openedMember.Key} {openedMember.Path} {member.Value?.Text ?? member.Exception?.Type}";
        }

        var value = (await walk.ObjectReader.DescribeAsync(openedPath.Targets[^1].ObjectIds, cancellationToken))[0];

        return isObject ? value.Identity.ToString()! : value.ItemCount is { } itemCount ? $"{itemCount}" : value.Name;
    }
}
