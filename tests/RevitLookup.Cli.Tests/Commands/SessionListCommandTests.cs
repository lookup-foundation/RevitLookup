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

using System.Text.Json;

namespace RevitLookup.Cli.Tests.Commands;

internal sealed class SessionListCommandTests
{
    [Test]
    public async Task SessionList_TwoOpenSessions_ListsBoth(CancellationToken cancellationToken)
    {
        // Arrange
        using var table = new TestTable();
        await table.OpenRevitAsync(processId: 200, cancellationToken);
        await table.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await table.RunAsync(["session", "list"], cancellationToken);

        // Assert
        var lines = result.Output.Split(Environment.NewLine);

        using (Assert.Multiple())
        {
            await Assert.That(result.ExitCode).IsEqualTo(0);
            await Assert.That(result.Error).IsEmpty();
            await Assert.That(lines[0]).Matches("^ID +REVIT +DOCUMENTS$");
            await Assert.That(lines[1]).IsEqualTo($"100  {table.RevitVersion}  Snowdon Towers Sample Architectural.rvt");
            await Assert.That(lines[2]).IsEqualTo($"200  {table.RevitVersion}  Snowdon Towers Sample Architectural.rvt");
        }
    }

    [Test]
    public async Task SessionList_CrashedRevit_ListsOnlyOpenRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var table = new TestTable();
        await table.OpenRevitAsync(processId: 100, cancellationToken);
        var crashedRevit = await table.OpenRevitAsync(processId: 200, cancellationToken);

        // Act
        crashedRevit.Dispose();
        await TestTable.WaitForSessionsAsync(table.RevitVersion, static sessions => sessions.Count == 1, cancellationToken);
        var result = await table.RunAsync(["session", "list", "--json", "id"], cancellationToken);

        // Assert
        await Assert.That(result.Output).IsEqualTo($$"""
            [
                { "id": 100 }
            ]

            """.ReplaceLineEndings());
    }

    [Test]
    public async Task SessionList_ClosedDocument_ListsNoDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var table = new TestTable();
        var revit = await table.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        revit.Addin.Revit.IsDocumentOpen = false;
        await TestTable.WaitForSessionsAsync(table.RevitVersion, static sessions => sessions[0].Documents.Count == 0, cancellationToken);
        var result = await table.RunAsync(["session", "list", "--json", "documents"], cancellationToken);

        // Assert
        using var json = JsonDocument.Parse(result.Output);
        await Assert.That(json.RootElement[0].GetProperty("documents").GetArrayLength()).IsEqualTo(0);
    }

    [Test]
    public async Task SessionList_ClosedRevit_PrintsMessage(CancellationToken cancellationToken)
    {
        // Act
        var result = await TestTable.RunAsync(["2027-closed"], ["session", "list"], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 0, Output: "", $"Revit 2027-closed is closed. Open Revit and repeat the command.{Environment.NewLine}"));
    }

    [Test]
    public async Task SessionList_JsonWithoutFields_ListsFields(CancellationToken cancellationToken)
    {
        // Act
        var result = await TestTable.RunAsync(["2027-closed"], ["session", "list", "--json"], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 0, string.Join(Environment.NewLine, "id", "revitVersion", "documents", ""), Error: ""));
    }
}
