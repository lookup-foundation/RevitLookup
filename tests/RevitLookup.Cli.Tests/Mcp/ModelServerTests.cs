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
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Cli.Tests.Scripts;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Search;
using RevitLookup.Ipc.Connections;
using RevitLookup.Testing.Timing;
using TUnit.Assertions.Enums;

namespace RevitLookup.Cli.Tests.Mcp;

internal sealed class ModelServerTests
{
    [Test]
    public async Task ListTools_ConnectedClient_DeclaresToolThatChangesModel(CancellationToken cancellationToken)
    {
        // Arrange
        await using var agent = await TestAgent.ConnectAsync("2027-closed", cancellationToken);

        // Act
        var tools = await agent.Client.ListToolsAsync(cancellationToken: cancellationToken);

        // Assert
        (string, bool?, bool?)[] expectedHints = [("find", true, null), ("get", true, null), ("run", false, true), ("sessions", true, null), ("set", false, true)];
        var hints = tools.OrderBy(static tool => tool.Name, StringComparer.Ordinal).Select(static tool => (tool.Name, tool.ProtocolTool.Annotations?.ReadOnlyHint, tool.ProtocolTool.Annotations?.DestructiveHint));
        await Assert.That(hints).IsEquivalentTo(expectedHints);
    }

    [Test]
    public async Task Get_ParametersOfDoor_ReturnsValuesOfWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var window = AddinClient.Open(revit.Addin.Connect(), NullLogger.Instance);
        await window.InitializeAsync(cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);

        var doors = await window.Search.FindAsync(new FindElementsRequest { Category = "Doors", Conditions = [], Skip = 0, Take = 1 }, cancellationToken);
        var members = await window.Inspection.ReadMembersAsync(new ReadMembersRequest { ObjectIds = [doors.Objects[0].ObjectId], MaxItemCount = 0, MaxTextLength = int.MaxValue, TimeLimitMilliseconds = int.MaxValue }, cancellationToken);
        var parameters = members.Objects[0].Members.Where(static member => member.Kind is MemberKind.Parameter).ToArray();

        // Act
        var result = await agent.CallForTextsAsync("get", $$"""{ "paths": ["{{doors.Objects[0].Path}}"] }""", cancellationToken);

        // Assert
        var lines = result.Texts[0].Split('\n');

        using (Assert.Multiple())
        {
            await Assert.That(parameters).IsNotEmpty();
            await Assert.That(result.IsError).IsFalse();

            foreach (var parameter in parameters)
            {
                var line = lines.Single(line => line.StartsWith($"{InspectionPath.CreateMemberPath(parameter)}\t", StringComparison.Ordinal));
                await Assert.That(line).EndsWith($"\t{parameter.Value!.Text}");
            }
        }
    }

    [Test]
    [Arguments("""{ "paths": ["875267", "875344"], "fields": ["WallType.Name", "Parameters['Length']"] }""", "get 875267 875344 --json WallType.Name,Parameters['Length']")]
    [Arguments("""{ "paths": ["875267.WallType.Width", "575211.Color.Red"] }""", "get 875267.WallType.Width 575211.Color.Red")]
    public async Task Get_SamePath_ReturnsOutputOfCommandLine(string arguments, string commandLine, CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);

        // Act
        var result = await agent.CallForTextsAsync("get", arguments, cancellationToken);
        var output = await registry.RunAsync(commandLine.Split(' '), cancellationToken);

        // Assert
        await Assert.That(output.ExitCode).IsEqualTo(0);
        await Assert.That(result.Texts).IsEquivalentTo([output.Output.ReplaceLineEndings("\n").TrimEnd('\n')]);
    }

    [Test]
    public async Task Find_MoreElementsThanLimit_ReturnsCountInSeparateText(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var brickWalls = revit.Walls.Where(static wall => wall.Name.Contains("Brick", StringComparison.Ordinal)).ToArray();
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);

        // Act
        var result = await agent.CallForTextsAsync("find", """{ "text": "Brick", "category": "Walls", "where": ["Length > 0"], "fields": ["Name"], "limit": 1 }""", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Texts).Count().IsEqualTo(2);
            await Assert.That(result.Texts[0]).IsEqualTo($"[\n    {{ \"$path\": \"{brickWalls[0].Id}\", \"Name\": \"{brickWalls[0].Name}\" }}\n]");
            await Assert.That(result.Texts[1]).IsEqualTo($"Showing 1 of {brickWalls.Length} elements. Set 'limit' to see more.");
        }
    }

    [Test]
    public async Task Find_CategoryClassAndLevel_ReturnsElementsThatMatchAll(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var doors = revit.Addin.Revit.Session.ActiveDocument!.GetElements("Doors").Where(static door => door.Level!.Name == "Level 1");
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);

        // Act
        var result = await agent.CallForTextsAsync("find", """{ "category": "Doors", "class": "FamilyInstance", "level": "Level 1", "fields": ["Name"], "limit": 1000 }""", cancellationToken);
        var otherClass = await agent.CallForTextsAsync("find", """{ "category": "Doors", "class": "Wall", "level": "Level 1", "fields": ["Name"], "limit": 1000 }""", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetPaths(result.Texts[0])).IsEquivalentTo(doors.Select(static door => $"{door.Id}"));
            await Assert.That(GetPaths(otherClass.Texts[0])).IsEmpty();
        }

        static IEnumerable<string> GetPaths(string text)
        {
            return JsonElement.Parse(text).EnumerateArray().Select(static element => element.GetProperty("$path").GetString()!);
        }
    }

    [Test]
    [Arguments(false, "W-1")]
    [Arguments(true, "W-2")]
    public async Task Set_ClientThatConfirmsChanges_AsksPersonFirst(bool isConfirmed, string expectedMark, CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await registry.RunAsync(["set", "875267", "--parameter", "Mark=W-1"], cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);
        agent.IsChangeConfirmed = isConfirmed;

        // Act
        await agent.CallAsync("find", """{ "category": "Walls" }""", cancellationToken);
        await agent.CallAsync("set", """{ "ids": [875267], "parameters": { "Mark": "W-2" } }""", cancellationToken);
        var mark = await registry.RunAsync(["get", "875267.Parameters['Mark']"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(agent.Requests).IsEquivalentTo(["set"]);
            await Assert.That(mark.Output).IsEqualTo($"{expectedMark}{Environment.NewLine}");
        }
    }

    [Test]
    public async Task Set_SeveralElements_ReturnsValuesAndWarnings(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);

        // Act
        var result = await agent.CallForTextsAsync("set", """{ "ids": [875267, "875344"], "parameters": { "Mark": "W-12", "Comments": 5 } }""", cancellationToken);

        // Assert
        await Assert.That(result.IsError).IsFalse();
        await Assert.That(result.Texts).IsEquivalentTo(
        [
            "ID\tPARAMETER\tVALUE\n875267\tMark\tW-12\n875267\tComments\t5\n875344\tMark\tW-12\n875344\tComments\t5",
            "Warning: Elements have duplicate \"Mark\" values."
        ]);
    }

    [Test]
    public async Task Set_RejectedValue_ReturnsErrorAndChangesNothing(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await registry.RunAsync(["set", "875267", "--parameter", "Mark=W-1"], cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);

        // Act
        var result = await agent.CallForTextsAsync("set", """{ "ids": [875267], "parameters": { "Mark": "W-2", "Length": "1000" } }""", cancellationToken);
        var mark = await registry.RunAsync(["get", "875267.Parameters['Mark']"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.IsError).IsTrue();
            await Assert.That(result.Texts[0]).StartsWith("Revit rolled back the transaction:");
            await Assert.That(mark.Output).IsEqualTo($"W-1{Environment.NewLine}");
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_ScriptWithoutCommit_ReturnsOutputAndUndoesChanges(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);
        using var script = new ScriptFile("""
                                          using RevitLookup.Playground.Revit.Model.Scripts;
                                          EmulatedModel.SetParameter(875267, "Comments", args[0]);
                                          Console.WriteLine("Written");
                                          Console.Error.WriteLine(args[1]);
                                          EmulatedModel.GetElement(875267).Dump("Width");
                                          """);

        // Act
        var result = await agent.CallForTextsAsync("run", $$"""{ "script": "{{JsonEncodedText.Encode(script.Path)}}", "arguments": ["Checked", "Level 1"] }""", cancellationToken);
        var comments = await registry.RunAsync(["get", "875267.Parameters['Comments']"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(agent.Requests).IsEquivalentTo(["run"]);
            await Assert.That(result.IsError).IsFalse();
            await Assert.That(result.Texts).IsEquivalentTo(
            [
                $"Written\nLevel 1\n[\n    {{ \"$path\": \"875267\", \"Width\": {revit.GetWall(875267).Width} }}\n]",
                "The changes are undone. Run the script with 'commit' to change the model."
            ], CollectionOrdering.Matching);

            await Assert.That(comments.Output).IsEqualTo($"null{Environment.NewLine}");
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    [Arguments(false, "null")]
    [Arguments(true, "Checked")]
    public async Task Run_ScriptWithCommit_AsksPersonFirst(bool isConfirmed, string expectedComments, CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);
        agent.IsChangeConfirmed = isConfirmed;
        using var script = new ScriptFile("""RevitLookup.Playground.Revit.Model.Scripts.EmulatedModel.SetParameter(875267, "Comments", "Checked");""");

        // Act
        await agent.CallAsync("run", $$"""{ "script": "{{JsonEncodedText.Encode(script.Path)}}", "commit": true }""", cancellationToken);
        var comments = await registry.RunAsync(["get", "875267.Parameters['Comments']"], cancellationToken);

        // Assert
        await Assert.That(comments.Output).IsEqualTo($"{expectedComments}{Environment.NewLine}");
    }

    [Test]
    [Arguments("script")]
    [Arguments("code")]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_FailedScript_ReturnsErrorWithLine(string argument, CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);
        using var script = new ScriptFile(string.Empty);
        var name = argument is "script" ? script.Path : "code";

        // Act
        var compilation = await RunAsync("int width = \"wide\";");
        var exception = await RunAsync("""
                                       Console.WriteLine("Started");
                                       throw new InvalidOperationException("No level");
                                       """);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(compilation.IsError).IsTrue();
            await Assert.That(compilation.Texts).IsEquivalentTo([$"{name}(1,13): error CS0029: Cannot implicitly convert type 'string' to 'int'"]);
            await Assert.That(exception.IsError).IsTrue();
            await Assert.That(exception.Texts).IsEquivalentTo(["Started", $"{name}(2): System.InvalidOperationException: No level\nThe exit code of the script is 1."], CollectionOrdering.Matching);
        }

        return;

        Task<ToolTexts> RunAsync(string code)
        {
            script.Write(code);

            return agent.CallForTextsAsync("run", $$"""{ "{{argument}}": "{{JsonEncodedText.Encode(argument is "script" ? script.Path : code)}}" }""", cancellationToken);
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_Code_RunsIt(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);
        const string code = """
                            using RevitLookup.Playground.Revit.Model.Scripts;
                            EmulatedModel.SetParameter(875267, "Comments", args[0]);
                            Console.WriteLine("Written");
                            """;

        // Act
        var result = await agent.CallForTextsAsync("run", $$"""{ "code": "{{JsonEncodedText.Encode(code)}}", "arguments": ["Checked"], "commit": true }""", cancellationToken);
        var comments = await registry.RunAsync(["get", "875267.Parameters['Comments']"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.IsError).IsFalse();
            await Assert.That(result.Texts).IsEquivalentTo(["Written"]);
            await Assert.That(comments.Output).IsEqualTo($"Checked{Environment.NewLine}");
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_CodeInLockedFolder_ReturnsResultOfScript(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);
        using var files = new ScriptFile(string.Empty);
        var (pathFile, endFile) = (files.GetPath("path"), files.GetPath("end"));
        const string code = """
                            using System.Runtime.CompilerServices;
                            using RevitLookup.Playground.Revit.Model.Scripts;
                            EmulatedModel.SetParameter(875267, "Comments", "Checked");
                            Console.WriteLine("Written");
                            File.WriteAllText($"{args[0]}.tmp", GetPath());
                            File.Move($"{args[0]}.tmp", args[0]);
                            while (!File.Exists(args[1])) Thread.Sleep(10);

                            static string GetPath([CallerFilePath] string path = "")
                            {
                                return path;
                            }
                            """;

        // Act
        var call = agent.CallForTextsAsync("run", $$"""{ "code": "{{JsonEncodedText.Encode(code)}}", "arguments": ["{{JsonEncodedText.Encode(pathFile)}}", "{{JsonEncodedText.Encode(endFile)}}"], "commit": true }""", cancellationToken);
        await Polling.WaitUntilAsync(() => File.Exists(pathFile) || call.IsCompleted, cancellationToken);
        using var folder = new LockedFolder(await File.ReadAllTextAsync(pathFile, cancellationToken));
        await File.WriteAllTextAsync(endFile, string.Empty, cancellationToken);
        var result = await call;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(folder.Exists).IsTrue();
            await Assert.That(result.IsError).IsFalse();
            await Assert.That(result.Texts).IsEquivalentTo(["Written"]);
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_LongOutput_ReturnsFirstLinesAndFullSize(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);
        using var script = new ScriptFile("""
                                          for (var index = 0; index < 100_000; index++)
                                          {
                                              Console.Write("123456789\n");
                                          }
                                          """);

        // Act
        var result = await agent.CallForTextsAsync("run", $$"""{ "script": "{{JsonEncodedText.Encode(script.Path)}}" }""", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.IsError).IsFalse();
            await Assert.That(result.Texts[0]).StartsWith("123456789\n");
            await Assert.That(result.Texts[0].Length).IsEqualTo(17_999);
            await Assert.That(result.Texts[1]).StartsWith("The response is cut. Showing 17,999 of 999,999 characters, about 10,000 of 555,555 tokens.");
        }
    }

    [Test]
    public async Task Get_Selection_ReturnsSelectedWalls(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await using var agent = await TestAgent.ConnectAsync([registry.RevitVersion], TimeProvider.System, cancellationToken);
        var emptyResult = await agent.CallForTextsAsync("get", """{ "paths": ["Selection"] }""", cancellationToken);
        revit.Addin.Selection.Select(revit.Walls.Take(2));

        // Act
        var result = await agent.CallForTextsAsync("get", """{ "paths": ["Selection"] }""", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(emptyResult.IsError).IsFalse();
            await Assert.That(emptyResult.Texts).IsEquivalentTo(["Selection: 0 items found."]);
            await Assert.That(result.IsError).IsFalse();
            await Assert.That(result.Texts).IsEquivalentTo([$"PATH\tNAME\tCLASS\n{revit.Walls[0].Id}\t{revit.Walls[0].Name}\tWall\n{revit.Walls[1].Id}\t{revit.Walls[1].Name}\tWall"]);
        }
    }

    [Test]
    public async Task Get_SeveralSessions_ListsSessionsAndRequestsArgument(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var revit = await registry.OpenRevitAsync(processId: 200, cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);

        // Act
        var sessions = await agent.CallForTextsAsync("sessions", "{}", cancellationToken);
        var result = await agent.CallForTextsAsync("get", """{ "paths": ["875267"] }""", cancellationToken);
        var selectedResult = await agent.CallForTextsAsync("get", """{ "paths": ["875267.Width"], "session": "200" }""", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(sessions.IsError).IsFalse();
            await Assert.That(sessions.Texts[0]).Contains("\n100\t").And.Contains("\n200\t");
            await Assert.That(result.IsError).IsTrue();
            await Assert.That(result.Texts[0].ReplaceLineEndings("\n")).IsEqualTo($"{sessions.Texts[0]}\n\nSeveral Revit sessions are open. Select one with 'session'.");
            await Assert.That(selectedResult.Texts).IsEquivalentTo([revit.GetWall(875267).Width]);
        }
    }

    [Test]
    public async Task Get_ObjectWithEmptyFields_ReturnsTableOfMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);

        // Act
        var result = await agent.CallForTextsAsync("get", """{ "paths": ["875267"], "fields": [] }""", cancellationToken);

        // Assert
        await Assert.That(result.Texts).HasSingleItem();
        await Assert.That(result.Texts[0]).StartsWith("MEMBER\tTYPE\tVALUE\n").And.Contains($"\nWidth\tDouble\t{revit.GetWall(875267).Width}\n");
    }

    [Test]
    public async Task Get_LongResponse_ReturnsFirstLinesAndFullSize(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);
        var names = await registry.RunAsync(["get", "875267", "--json"], cancellationToken);
        var fields = names.Output.Split(Environment.NewLine).Where(static name => name.Length > 0).ToArray();
        var walls = await registry.RunAsync(["find", "--category", "Walls"], cancellationToken);
        var ids = walls.Output.Split(Environment.NewLine).Skip(1).Where(static line => line.Length > 0).Select(static line => line.Split(' ')[0]).ToArray();

        // Act
        var result = await agent.CallForTextsAsync("get", $$"""{ "paths": {{InspectionJson.FormatTexts(ids)}}, "fields": {{InspectionJson.FormatTexts(fields)}} }""", cancellationToken);
        var output = await registry.RunAsync(["get", ..ids, "--json", string.Join(',', fields)], cancellationToken);

        // Assert
        var fullText = output.Output.ReplaceLineEndings("\n").TrimEnd('\n');

        using (Assert.Multiple())
        {
            await Assert.That(result.IsError).IsFalse();
            await Assert.That(result.Texts).Count().IsEqualTo(2);
            await Assert.That(result.Texts[0].Length).IsLessThanOrEqualTo(18_000);
            await Assert.That(fullText).StartsWith($"{result.Texts[0]}\n");
            await Assert.That(result.Texts[1]).StartsWith($"The response is cut. Showing {result.Texts[0].Length:N0} of {fullText.Length:N0} characters, about ");
            await Assert.That(result.Texts[1]).EndsWith("Read fewer paths in one call, or select the members with 'fields'.");
        }
    }

    [Test]
    [Arguments("get", """{ "path": ["875267"] }""", "The argument 'path' is unknown. The arguments are: paths, fields, limit, session, document.")]
    [Arguments("get", "{}", "The argument 'paths' is required.")]
    [Arguments("get", """{ "paths": [] }""", "The argument 'paths' is required.")]
    [Arguments("get", """{ "paths": "875267" }""", "The argument 'paths' requires a list of texts.")]
    [Arguments("get", """{ "paths": ["1"] }""", "'1' is not found. List the elements with 'find' and the members of an element with 'get'.")]
    [Arguments("get", """{ "paths": ["875267"], "fields": ["Colour"] }""", "The field 'Colour' is unknown. Call 'get' without 'fields' to see the fields.")]
    [Arguments("get", """{ "paths": ["875267.CurtainGrid"], "fields": ["Name"] }""", "'875267.CurtainGrid' is a single value. Remove 'fields' to read it.")]
    [Arguments("get", """{ "paths": ["875267.Width"], "fields": ["GetHashCode"] }""", "'875267.Width' is a single value. Remove 'fields' to read it.")]
    [Arguments("get", """{ "paths": ["875267.Flip"] }""", "'875267.Flip' can change the model. Select a member that only reads it.")]
    [Arguments("get", """{ "paths": ["875267.LookupParameter"] }""", "'875267.LookupParameter' requires arguments. Select a method without arguments.")]
    [Arguments("get", """{ "paths": ["875267.GetOrderedParameters().ConvertAll"] }""", "'875267.GetOrderedParameters().ConvertAll' is a generic method. Select a method without type parameters.")]
    [Arguments("find", """{ "limit": 0 }""", "The argument 'limit' requires a whole number from 1.")]
    [Arguments("find", """{ "where": ["Length"] }""", "The condition 'Length' requires a parameter, a sign (= != > >= < <=), and a value, for example \"Length > 5000\".")]
    [Arguments("find", """{ "document": "Closed" }""", "The document 'Closed' is closed. Open it in Revit, or select an open one: 'Snowdon Towers Sample Architectural.rvt'.")]
    [Arguments("run", """{ "arguments": ["Level 1"] }""", "The tool requires one of the arguments 'script' and 'code'.")]
    [Arguments("run", """{ "script": "Check walls.cs", "code": "return 0;" }""", "The tool requires one of the arguments 'script' and 'code'.")]
    [Arguments("run", """{ "script": "missing.cs" }""", "The script 'missing.cs' is not found. Write the path of a C# file.")]
    [Arguments("run", """{ "script": "missing.cs", "commit": "yes" }""", "The argument 'commit' requires true or false.")]
    [Arguments("set", """{ "ids": [875267], "parameters": { "Mark": null } }""", "The argument 'parameters' requires an object with names and texts, for example { \"Mark\": \"W-12\" }.")]
    public async Task Call_WrongArguments_ReturnsNextAction(string tool, string arguments, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);

        // Act
        var result = await agent.CallForTextsAsync(tool, arguments, cancellationToken);

        // Assert
        await Assert.That(result.IsError).IsTrue();
        await Assert.That(result.Texts).IsEquivalentTo([expectedText]);
    }

    [Test]
    public async Task Call_ClosedRevit_ReturnsNextAction(CancellationToken cancellationToken)
    {
        // Arrange
        await using var agent = await TestAgent.ConnectAsync("2027-closed", cancellationToken);

        // Act
        var sessions = await agent.CallForTextsAsync("sessions", "{}", cancellationToken);
        var result = await agent.CallForTextsAsync("get", """{ "paths": ["875267"] }""", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(sessions.IsError).IsFalse();
            await Assert.That(sessions.Texts).IsEquivalentTo(["Revit is closed. Open Revit and repeat the command."]);
            await Assert.That(result.IsError).IsTrue();
            await Assert.That(result.Texts).IsEquivalentTo(["Revit is closed. Open Revit and repeat the command."]);
        }
    }

    [Test]
    public async Task Call_RevitThatOpensLater_ReadsModel(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);
        var closedResult = await agent.CallForTextsAsync("get", """{ "paths": ["875267.Width"] }""", cancellationToken);
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await agent.CallForTextsAsync("get", """{ "paths": ["875267.Width"] }""", cancellationToken);

        // Assert
        await Assert.That(closedResult.IsError).IsTrue();
        await Assert.That(result.IsError).IsFalse();
    }
}
