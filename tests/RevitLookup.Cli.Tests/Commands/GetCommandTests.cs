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
using RevitLookup.Contracts.Inspection;
using TUnit.Assertions.Enums;

namespace RevitLookup.Cli.Tests.Commands;

internal sealed class GetCommandTests
{
    [Test]
    public async Task Get_TwoOpenSessions_PrintsTableAndRequestsOption(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await registry.OpenRevitAsync(processId: 200, cancellationToken);

        // Act
        var result = await registry.RunAsync(["get", "875267"], cancellationToken);
        var selectedResult = await registry.RunAsync(["get", "875267.Width", "--session", "200"], cancellationToken);
        var yearResult = await registry.RunAsync(["get", "875267.Width", "--session", registry.RevitVersion], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.ExitCode).IsEqualTo(1);
            await Assert.That(result.Output).IsEmpty();
            await Assert.That(result.Error).Contains($"{Environment.NewLine}100  ");
            await Assert.That(result.Error).Contains($"{Environment.NewLine}200  ");
            await Assert.That(result.Error).EndsWith($"Several Revit sessions are open. Select one with '--session <id>'.{Environment.NewLine}");
            await Assert.That(selectedResult.ExitCode).IsEqualTo(0);
            await Assert.That(yearResult.ExitCode).IsEqualTo(1);
            await Assert.That(yearResult.Error).EndsWith($"Several sessions of Revit {registry.RevitVersion} are open. Select one with '--session <id>'.{Environment.NewLine}");
        }
    }

    [Test]
    public async Task Get_Width_PrintsOnlyWidth(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["get", "875267.Width"], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 0, $"{revit.GetWall(875267).Width}{Environment.NewLine}", Error: string.Empty));
    }

    [Test]
    public async Task Get_Selection_PrintsSelectedWalls(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var emptyResult = await registry.RunAsync(["get", "Selection"], cancellationToken);
        revit.Addin.Selection.Select(revit.Walls.Take(2));

        // Act
        var result = await registry.RunAsync(["get", "Selection"], cancellationToken);
        var limitedResult = await registry.RunAsync(["get", "Selection", "--limit", "1"], cancellationToken);
        var jsonResult = await registry.RunAsync(["get", "Selection", "--json", "Name"], cancellationToken);
        var widthResult = await registry.RunAsync(["get", "Selection[1].Width"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(emptyResult).IsEqualTo(new CommandResult(ExitCode: 0, Output: string.Empty, $"Selection: 0 items found.{Environment.NewLine}"));
            await Assert.That(result.Error).IsEmpty();
            await Assert.That(result.Output.Split(Environment.NewLine).Select(static line => line.Split(' ')[0])).IsEquivalentTo(["PATH", $"{revit.Walls[0].Id}", $"{revit.Walls[1].Id}", string.Empty], CollectionOrdering.Matching);
            await Assert.That(limitedResult.Error).Contains("Selection: Showing 1 of 2 items.");
            await Assert.That(jsonResult.Output).Contains($$"""{ "$path": "{{revit.Walls[1].Id}}", "Name": "{{revit.Walls[1].Name}}" }""");
            await Assert.That(widthResult.Output).IsEqualTo($"{revit.GetWall(revit.Walls[1].Id).Width}{Environment.NewLine}");
        }
    }

    [Test]
    public async Task Get_VariantsAndOneOfThem_PrintsArgumentsAndValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["get", "Samples['Sample 1'].GetNextDay()", "--limit", "2"], cancellationToken);
        var variantResult = await registry.RunAsync(["get", "Samples['Sample 1'].GetNextDay()['Sunday']"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Output).IsEqualTo($"Sunday: Monday{Environment.NewLine}Monday: Tuesday{Environment.NewLine}");
            await Assert.That(variantResult).IsEqualTo(new CommandResult(ExitCode: 0, $"Monday{Environment.NewLine}", Error: string.Empty));
        }
    }

    [Test]
    [Arguments("875211.BoundingBox", "Max", "875211.BoundingBox[\"Model\"]")]
    [Arguments("875211.Location.Curve.GetEndPoint()", "X", "875211.Location.Curve.GetEndPoint()[\"Start\"]")]
    public async Task Get_PathOfVariant_PrintsSameVariant(string path, string field, string expectedPath, CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["get", path, "--json", field], cancellationToken);

        // Assert
        using var document = JsonDocument.Parse(result.Output);
        var variants = document.RootElement.EnumerateArray().ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(variants[0].GetProperty("$path").GetString()).IsEqualTo(expectedPath);

            for (var index = 0; index < variants.Length; index++)
            {
                var resultByName = await registry.RunAsync(["get", variants[index].GetProperty("$path").GetString()!, "--json", field], cancellationToken);
                var resultByIndex = await registry.RunAsync(["get", $"{path}[{index}]", "--json", field], cancellationToken);

                await Assert.That(resultByName.Output).Contains(variants[index].GetRawText());
                await Assert.That(resultByIndex.Output).IsEqualTo(resultByName.Output);
            }
        }
    }

    [Test]
    public async Task Get_JsonFieldsOfTwoWalls_PrintsOneObjectOnEachLine(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var firstWall = revit.GetWall(875267);
        var secondWall = revit.GetWall(875344);

        // Act
        var result = await registry.RunAsync(["get", "875267", "875344", "--json", "WallType.Name,Width"], cancellationToken);

        // Assert
        await Assert.That(result.Output).IsEqualTo($$"""
            [
                { "$path": "875267", "WallType.Name": "{{firstWall.Name}}", "Width": {{firstWall.Width}} },
                { "$path": "875344", "WallType.Name": "{{secondWall.Name}}", "Width": {{secondWall.Width}} }
            ]

            """.ReplaceLineEndings());
    }

    [Test]
    public async Task Get_JsonFieldOfTwoWalls_RequestsEachWallOnce(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        await registry.RunAsync(["get", "875267", "875344", "--json", "Width"], cancellationToken);

        // Assert
        await Assert.That(revit.InspectionRequests).IsEquivalentTo([nameof(IInspection.OpenAsync), nameof(IInspection.OpenAsync), nameof(IInspection.ReadMembersAsync)], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Get_JsonOfObjectWithItems_ContainsTheirNumber(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["get", "875267.Geometry", "--json", "[0].Volume"], cancellationToken);

        // Assert
        await Assert.That(result.Output).Contains("\"$itemCount\": 1, \"[0].Volume\": ");
    }

    [Test]
    public async Task Get_ElementOfLinkedDocument_PrintsItsValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var link = revit.Addin.Revit.Session.ActiveDocument!.GetElements("RVT Links")[0];

        // Act
        var result = await registry.RunAsync(["get", $"{link.Id}.GetLinkDocument().875267", "--json", "Id"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.ExitCode).IsEqualTo(0);
            await Assert.That(result.Output).Contains($"\"$path\": \"{link.Id}.GetLinkDocument().875267\"");
        }
    }

    [Test]
    public async Task Get_JsonWithoutFields_ListsMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["get", "875267", "--json"], cancellationToken);

        // Assert
        var members = result.Output.Split(Environment.NewLine);

        using (Assert.Multiple())
        {
            await Assert.That(members).Contains("Width");
            await Assert.That(members).Contains("Parameters[\"ALL_MODEL_MARK\"]");
        }
    }

    [Test]
    public async Task Get_LengthParameter_PrintsNumberOfApiAndTextInUnitsOfProject(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["get", "875267.Parameters['Length']"], cancellationToken);
        var jsonResult = await registry.RunAsync(["get", "875267", "--json", "Parameters['Length']"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Output).Matches(@"^\d+(\.\d+)? mm\s+$");
            await Assert.That(jsonResult.Output).Matches($$"""\{ "\$path": "875267", "Parameters\['Length'\]": \{ "internalValue": \d+\.\d+, "text": "{{result.Output.Trim()}}" \} \}""");
        }
    }

    [Test]
    [Arguments("875267.Parameters[\"Mark\"]")]
    [Arguments("875267.Parameters['Mark']")]
    [Arguments("875267.Parameters[\"ALL_MODEL_MARK\"]")]
    public async Task Get_ParameterKey_PrintsValue(string path, CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await registry.RunAsync(["set", "875267", "--parameter", "Mark=W-12"], cancellationToken);

        // Act
        var result = await registry.RunAsync(["get", path], cancellationToken);

        // Assert
        await Assert.That(result.Output).IsEqualTo($"W-12{Environment.NewLine}");
    }

    [Test]
    public async Task Get_MethodWithoutParentheses_PrintsSameItems(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var wall = revit.Walls.Single(static wall => wall.Id == 875267);

        // Act
        var result = await registry.RunAsync(["get", "875267.FindInserts"], cancellationToken);
        var resultWithParentheses = await registry.RunAsync(["get", "875267.FindInserts()"], cancellationToken);

        // Assert
        await Assert.That(result.Output).IsEqualTo(string.Concat(wall.Document.GetOpenings(wall).Select(static opening => $"{opening.Name}, ID{opening.Id}{Environment.NewLine}")));
        await Assert.That(resultWithParentheses).IsEqualTo(result);
    }

    [Test]
    public async Task Get_LongList_StatesFullSize(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["get", "875267.Parameters", "--limit", "3"], cancellationToken);
        var jsonResult = await registry.RunAsync(["get", "875267.Parameters", "--limit", "3", "--json", "Definition.Name"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Output).IsEqualTo(string.Join(Environment.NewLine, "Base Constraint", "Base Extension Distance", "Base is Attached", string.Empty));
            await Assert.That(result.Error).IsEqualTo($"875267.Parameters: Showing 3 of 28 items. Set '--limit' to see more.{Environment.NewLine}");
            await Assert.That(jsonResult.Output).Contains("""{ "$path": "875267.Parameters[0]", "Definition.Name": "Base Constraint" },""");
            await Assert.That(jsonResult.Error).IsEqualTo(result.Error);
        }
    }

    [Test]
    public async Task Get_Element_PrintsTableOfMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["get", "875267"], cancellationToken);

        // Assert
        var lines = result.Output.Split(Environment.NewLine);

        using (Assert.Multiple())
        {
            await Assert.That(lines[0]).Matches("^MEMBER +TYPE +VALUE$");
            await Assert.That(lines).Contains(line => line.StartsWith("Width ", StringComparison.Ordinal) && line.EndsWith($" {revit.GetWall(875267).Width}", StringComparison.Ordinal));
        }
    }

    [Test]
    [Arguments("875267.Missing", "'Missing' is not found.")]
    [Arguments("1.Width", "'1' is not found.")]
    [Arguments("875267.Flip", "'875267.Flip' can change the model.")]
    [Arguments("875267.GetTopFaces", "'875267.GetTopFaces' failed with ArgumentException: The host object is not a roof, a floor, or a ceiling.")]
    [Arguments("Samples['Sample 1'].GetSegmentLength()['Fitting']", "'Samples[\"Sample 1\"].GetSegmentLength()[\"Fitting\"]' failed with ArgumentException: The ElementId segmentId does not correspond to a valid section segment member.")]
    public async Task Get_MemberWithoutValue_PrintsError(string path, string expectedError, CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["get", path], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.ExitCode).IsEqualTo(1);
            await Assert.That(result.Output).IsEmpty();
            await Assert.That(result.Error).StartsWith(expectedError);
        }
    }

    [Test]
    [Arguments("875267.Width", "")]
    [Arguments("875267.Width", "GetHashCode")]
    [Arguments("875267.Name", "Length")]
    [Arguments("875267.WallType.Kind", "")]
    [Arguments("875267.CurtainGrid", "")]
    public async Task Get_JsonOfSimpleValue_PrintsError(string path, string fields, CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(fields.Length == 0 ? ["get", path, "--json"] : ["get", path, "--json", fields], cancellationToken);

        // Assert
        await Assert.That(result.ExitCode).IsEqualTo(1);
        await Assert.That(result.Error).StartsWith($"'{path}' is a single value.");
    }

    [Test]
    public async Task Get_JsonOfColor_ListsMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["get", "575211.Color", "--json"], cancellationToken);

        // Assert
        await Assert.That(result.Output.Split(Environment.NewLine)).Contains("Red");
    }

    [Test]
    public async Task Get_UnknownField_PrintsError(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["get", "875267", "--json", "Width,Missing"], cancellationToken);

        // Assert
        await Assert.That(result.ExitCode).IsEqualTo(1);
        await Assert.That(result.Error).StartsWith("The field 'Missing' is unknown.");
    }

    [Test]
    [Arguments("Snowdon Towers Sample Architectural.rvt", 0)]
    [Arguments("snowdon towers sample architectural", 0)]
    [Arguments("Office", 1)]
    public async Task Get_DocumentTitle_SelectsDocument(string title, int expectedExitCode, CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["get", "875267.Width", "--document", title], cancellationToken);

        // Assert
        await Assert.That(result.ExitCode).IsEqualTo(expectedExitCode);
    }
}
