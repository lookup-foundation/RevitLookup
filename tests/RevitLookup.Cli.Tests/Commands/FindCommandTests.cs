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

namespace RevitLookup.Cli.Tests.Commands;

internal sealed class FindCommandTests
{
    [Test]
    public async Task Find_ManyElements_PrintsFirstElementsAndFullSize(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var brickWalls = revit.Walls.Where(static wall => wall.Name.Contains("Brick", StringComparison.Ordinal)).ToArray();

        // Act
        var result = await registry.RunAsync(["find", "Brick", "--category", "Walls"], cancellationToken);
        var limitedResult = await registry.RunAsync(["find", "Brick", "--category", "Walls", "--limit", "1"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Output.Split(Environment.NewLine)).Count().IsEqualTo(32).Because("the table has a header, 30 rows, and the last line break");
            await Assert.That(result.Error).IsEqualTo($"Showing 30 of {brickWalls.Length} elements. Set '--limit' to see more.{Environment.NewLine}");
            await Assert.That(limitedResult.Output).IsEqualTo($"""
                ID      {"NAME".PadRight(brickWalls[0].Name.Length)}  CLASS
                {brickWalls[0].Id}  {brickWalls[0].Name}  Wall

                """.ReplaceLineEndings());
        }
    }

    [Test]
    public async Task Find_View_PrintsSameNameAsGet(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["find", "Floor Plan", "--limit", "1"], cancellationToken);
        var valueResult = await registry.RunAsync(["get", "Document", "--json", "ActiveView"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Output).IsEqualTo("""
                ID      NAME                 CLASS
                850211  Floor Plan: Level 1  ViewPlan

                """.ReplaceLineEndings());

            await Assert.That(valueResult.Output).Contains("Floor Plan: Level 1, ID850211");
        }
    }

    [Test]
    public async Task Find_SeveralConditions_ReturnsElementsThatMeetAll(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await registry.RunAsync(["set", "875267", "875344", "--parameter", "Mark=W-12"], cancellationToken);
        await registry.RunAsync(["set", "875344", "--parameter", "Comments=Checked"], cancellationToken);

        // Act
        var result = await registry.RunAsync(["find", "--where", "Mark = W-12", "--where", "Comments = Checked", "--where", "Length > 1000", "--json", "Id"], cancellationToken);
        var emptyResult = await registry.RunAsync(["find", "--where", "Mark = W-12", "--where", "Length < 0"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Output.Split("$path")).Count().IsEqualTo(2);
            await Assert.That(result.Output).Contains("\"$path\": \"875344\"");
            await Assert.That(emptyResult).IsEqualTo(new CommandResult(ExitCode: 0, Output: string.Empty, $"0 elements found.{Environment.NewLine}"));
        }
    }

    [Test]
    public async Task Find_ClassAndLevel_ReturnsMatchingElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["find", "--class", "Wall", "--level", "Level 1", "--limit", "1000", "--json", "LevelId,Category"], cancellationToken);

        // Assert
        var rows = result.Output.Split(Environment.NewLine).Where(static line => line.Contains("$path", StringComparison.Ordinal)).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(rows).IsNotEmpty();
            await Assert.That(rows).All(static row => row.Contains("\"LevelId\": \"Level 1", StringComparison.Ordinal) && row.Contains("\"Category\": \"Walls", StringComparison.Ordinal));
        }
    }

    [Test]
    public async Task Find_ClosedDocument_PrintsError(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        revit.Addin.Revit.CloseDocument(revit.Addin.Revit.Session.ActiveDocument!);

        // Act
        var result = await registry.RunAsync(["find", "Brick"], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 1, Output: string.Empty, $"The document is closed. Open it in Revit and repeat the command.{Environment.NewLine}"));
    }
}
