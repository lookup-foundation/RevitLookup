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

namespace RevitLookup.Cli.Tests;

internal sealed class CliExecutableTests
{
    [Test]
    public async Task Run_SeparateProcess_PrintsDataAndMessagesSeparately(CancellationToken cancellationToken)
    {
        // Arrange
        using var table = new TestTable();
        await table.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var width = await CliExecutable.RunAsync(table.RevitVersion, ["get", "875267.Width"], cancellationToken);
        var walls = await CliExecutable.RunAsync(table.RevitVersion, ["find", "Brick", "--category", "Walls", "--limit", "1", "--json", "Name"], cancellationToken);
        var wrongCommand = await CliExecutable.RunAsync(table.RevitVersion, ["get"], cancellationToken);
        var missingElement = await CliExecutable.RunAsync(table.RevitVersion, ["get", "1"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(width).IsEqualTo(new CommandResult(ExitCode: 0, $"1.2171916010498687{Environment.NewLine}", Error: ""));
            await Assert.That(walls.Output).IsEqualTo("""
                [
                    { "$path": "875267", "Name": "Exterior - Brick on CMU" }
                ]

                """.ReplaceLineEndings());
            await Assert.That(walls.Error).IsEqualTo($"Showing 1 of 42 elements. Set '--limit' to see more.{Environment.NewLine}");
            await Assert.That(wrongCommand.ExitCode).IsEqualTo(2);
            await Assert.That(wrongCommand.Output).IsEmpty();
            await Assert.That(missingElement.ExitCode).IsEqualTo(1);
            await Assert.That(missingElement.Output).IsEmpty();
        }
    }
}
