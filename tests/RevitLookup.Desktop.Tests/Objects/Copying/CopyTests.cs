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

using System.Globalization;
using System.Text.Json;
using Autodesk.Revit.DB;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Platform;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sections.Settings.Mcp.Clients;
using RevitLookup.Desktop.Sections.Workspace;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Objects.Menus;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Units;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;
using CliCommandLine = RevitLookup.Cli.Commands.CommandLine;
using CliRevitConnector = RevitLookup.Cli.Sessions.RevitConnector;

namespace RevitLookup.Desktop.Tests.Objects.Copying;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class CopyTests
{
    [Test]
    public async Task Copy_IdsOfFiftyWalls_CopiesFiftyLines(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Walls.Take(50).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, [..walls]);
        await SelectAllObjectsAsync(window, cancellationToken);

        // Act
        await window.OpenMenuAsync(window.ObjectTable.FindVisible<ComparedCell>().First(), cancellationToken);
        window.ClickMenu("Copy");
        var text = await window.CopyAsync(() => window.ClickMenu("IDs"), cancellationToken);

        // Assert
        await Assert.That(text.Split(Environment.NewLine)).IsEquivalentTo(walls.Select(wall => wall.Id.ToString(CultureInfo.InvariantCulture)), CollectionOrdering.Matching);
    }

    [Test]
    public async Task Copy_FiveThousandRows_DrawsWindowDuringReading(CancellationToken cancellationToken)
    {
        // Arrange
        const int rowCount = 5_000;

        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [..desktop.Addin.Revit.Session.ActiveDocument!.Elements.Take(rowCount)]);
        await SelectAllObjectsAsync(window, cancellationToken);

        // Act
        var frameCount = 0;
        var copying = window.Inspector.CreateCopyTextAsync(CopyFormat.Id);

        while (!copying.IsCompleted)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(1), cancellationToken);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            frameCount++;
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((await copying)!.Split(Environment.NewLine).Length).IsEqualTo(rowCount);
            await Assert.That(frameCount).IsGreaterThan(1).Because("the window reads the rows in portions");
        }
    }

    [Test]
    public async Task Copy_HeaderOfGroup_PreservesClipboard(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        await window.Clipboard!.SetTextAsync("Previous text");
        window.Select("Element");

        // Act
        window.Press(PhysicalKey.C, RawInputModifiers.Control);
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(await window.Clipboard!.TryGetTextAsync()).IsEqualTo("Previous text");
    }

    [Test]
    public async Task Copy_RowsSelectedFromEnd_CopiesLinesInOrderOfList(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Select("StructuralUsage");
        window.Click(window.FindListRow("Flipped"), RawInputModifiers.Control);
        window.Click(window.FindListRow("CrossSection"), RawInputModifiers.Control);

        // Act
        var text = await window.CopyAsync(() => window.Press(PhysicalKey.C, RawInputModifiers.Control), cancellationToken);

        // Assert
        await Assert.That(text.Split(Environment.NewLine)).IsEquivalentTo(["Vertical", "true", "NonBearing"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Copy_CellOfTable_CopiesValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [..desktop.Walls.Take(3)]);
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        ConnectedDesktop.RunJobs();
        window.ShowColumn("Unconnected Height");
        var cell = window.GetCells("Unconnected Height")[1];
        window.Click(cell);

        // Act
        var text = await window.CopyAsync(() => window.Press(PhysicalKey.C, RawInputModifiers.Control), cancellationToken);

        // Assert
        await Assert.That(text).IsEqualTo(cell.Value!.CompleteText);
    }

    [Test]
    public async Task Copy_AllRows_ExcludesGroupsAndFilteredMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Select("CrossSection");
        window.Press(PhysicalKey.A, RawInputModifiers.Control);

        // Act
        var allNames = await window.CopyAsync(() => _ = CopyNamesAsync(), cancellationToken);
        var expectedNames = window.Members.Select(member => member.Name).ToArray();
        window.Inspector.CurrentStep!.SearchText = "Stacked";
        ConnectedDesktop.RunJobs();
        var filteredNames = await window.CopyAsync(() => _ = CopyNamesAsync(), cancellationToken);

        // Assert
        var expectedFilteredNames = window.Members.Select(member => member.Name).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(expectedFilteredNames.Length).IsBetween(2, 10);
            await Assert.That(allNames.Split(Environment.NewLine)).IsEquivalentTo(expectedNames, CollectionOrdering.Matching);
            await Assert.That(filteredNames.Split(Environment.NewLine)).IsEquivalentTo(expectedFilteredNames, CollectionOrdering.Matching);
        }

        async Task CopyNamesAsync()
        {
            await window.Clipboard!.SetTextAsync(await window.Inspector.CreateCopyTextAsync(CopyFormat.MemberName));
        }
    }

    [Test]
    public async Task Copy_CutText_CopiesCompleteTextAndReadsItOnce(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var completeText = string.Join('\n', Enumerable.Range(1, 1000).Select(number => $"Line {number}"));
        var wall = desktop.Walls[0];
        desktop.Change(wall, "ALL_MODEL_INSTANCE_COMMENTS", completeText);
        var window = await desktop.RequestWindowAsync(cancellationToken, wall.GetParameter("ALL_MODEL_INSTANCE_COMMENTS").Object);
        window.Resize(1400, 2400);
        await window.WaitForMembersAsync(cancellationToken);
        var requestCount = desktop.Requests!.Count("inspection/readMembers");
        window.Select("AsString()");

        // Act
        var firstText = await window.CopyAsync(() => window.Press(PhysicalKey.C, RawInputModifiers.Control), cancellationToken);
        var secondText = await window.CopyAsync(() => window.Press(PhysicalKey.C, RawInputModifiers.Control), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.GetMember("AsString()").Text!.Length).IsLessThan(completeText.Length);
            await Assert.That(firstText).IsEqualTo(completeText);
            await Assert.That(secondText).IsEqualTo(completeText);
            await Assert.That(desktop.Requests!.Count("inspection/readMembers") - requestCount).IsEqualTo(1).Because("the pane at the right and both copies use one reading");
        }
    }

    [Test]
    public async Task Copy_RoundedNumber_CopiesAllDigits(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { DecimalDigitCount = 2 });
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Select("Width");

        // Act
        var text = await window.CopyAsync(() => window.Press(PhysicalKey.C, RawInputModifiers.Control), cancellationToken);

        // Assert
        await Assert.That(text).IsEqualTo(GetWidth(desktop.Walls[0]).ToString(CultureInfo.InvariantCulture));
    }

    [Test]
    public async Task GetCopyChoices_ArgumentOfEvent_HasNeitherPathNorCode(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var structure = await desktop.GetService<IInspection>().OpenAsync(new OpenObjectRequest { Path = $"{desktop.Walls[0].Id}.WallType.GetCompoundStructure()" }, cancellationToken);

        // Act
        window.Inspector.OpenPath([new ObjectTarget { ObjectId = structure.ObjectId, Name = "Structure" }]);
        await window.WaitAsync(() => window.OpenedObject?.ObjectId == structure.ObjectId && window.Members.Count > 0, cancellationToken);
        window.Select("LayerCount");
        var formats = window.Inspector.CurrentStep!.GetCopyFormats([]).Formats;

        // Assert
        await Assert.That(formats).IsEquivalentTo([CopyFormat.Value, CopyFormat.MemberName, CopyFormat.NameAndValue, CopyFormat.ObjectName, CopyFormat.Json]);
    }

    [Test]
    [Arguments("WallType", "WallType", true)]
    [Arguments("Orientation", "Orientation", true)]
    [Arguments("FindInserts()", "FindInserts", true)]
    [Arguments("Width", "Width", false)]
    [Arguments("CurtainGrid", "CurtainGrid", false)]
    public async Task Paste_CopiedPath_OpensSameValue(string name, string expectedMember, bool isStep, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Resize(1400, 1200);
        await window.WaitForMembersAsync(cancellationToken);
        await window.OpenMenuAsync(window.FindListRow(name), cancellationToken);
        window.ClickMenu("Copy");
        var path = await window.CopyAsync(() => window.ClickMenu("Path"), cancellationToken);

        // Act
        await desktop.Addin.OpenWindowAsync(desktop.Walls[1].Object);
        await window.WaitAsync(() => window.OpenedObject?.Element?.ElementId == desktop.Walls[1].Id, cancellationToken);
        await window.SearchAsync(path, cancellationToken);
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep.Rows.Count: > 0 }, cancellationToken);

        // Assert
        var expectedSteps = isStep ? new[] { $"Wall {desktop.Walls[0].Id}", name is "FindInserts()" ? $"{name} ({desktop.Walls[0].Document.GetOpenings(desktop.Walls[0]).Count()})" : name } : [$"Wall {desktop.Walls[0].Id}"];

        using (Assert.Multiple())
        {
            await Assert.That(path).IsEqualTo($"{desktop.Walls[0].Id}.{expectedMember}");
            await Assert.That(window.Inspector.Path.Select(step => step.Target.Name)).IsEquivalentTo(expectedSteps, CollectionOrdering.Matching);
            await Assert.That(window.Inspector.CurrentStep!.SelectedRow?.Name).IsEqualTo(isStep ? null : name);
        }
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Paste_TerminalCommand_ReadsSelectedRows(bool isInPath, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        if (isInPath)
        {
            desktop.AddTerminalProgram();
        }

        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Select("WallType");
        window.Click(window.FindListRow("Width"), RawInputModifiers.Control);
        await window.OpenMenuAsync(window.FindListRow("WallType"), cancellationToken);
        window.ClickMenu("Copy");

        // Act
        var command = await window.CopyAsync(() => window.ClickMenu("Terminal Command"), cancellationToken);

        // Assert
        var program = isInPath ? "revitlookup" : ServerEntry.Installed.Command!;
        var arguments = command[program.Length..];
        var root = CliCommandLine.CreateRootCommand(new CliRevitConnector(static () => [], TimeProvider.System), TextWriter.Null);

        using (Assert.Multiple())
        {
            await Assert.That(command).IsEqualTo($"{program} get \"{desktop.Walls[0].Id}.WallType\" \"{desktop.Walls[0].Id}.Width\"");
            await Assert.That(root.Parse(arguments).Errors).IsEmpty();
        }
    }

    [Test]
    public async Task Copy_TerminalCommandOfTreeRow_ReadsElement(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.AddTerminalProgram();
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        var command = await window.ViewModel.Explorer!.CreateCopyTextAsync(CopyFormat.Command);

        // Assert
        await Assert.That(command).IsEqualTo($"revitlookup get \"{desktop.Walls[0].Id}\"");
    }

    [Test]
    public async Task Paste_CopiedPathOfVariant_OpensSameVariant(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Members.First(static member => member.Member.Name is "BoundingBox").OpenCommand.Execute(null);
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep: ItemsStep { Rows: [_, ItemRow { IsUnread: false }] } }, cancellationToken);
        var variants = window.Inspector.CurrentStep!;
        variants.SelectedRow = variants.Rows[1];

        // Act
        var path = await window.Inspector.CreateCopyTextAsync(CopyFormat.Path);
        await window.SearchAsync(path!, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(path).IsEqualTo($"{desktop.Walls[0].Id}.BoundingBox[\"Active view\"]");
            await Assert.That(window.OpenedObject!.Path).IsEqualTo(path);
            await Assert.That(window.OpenedObject!.Type).IsEqualTo("Autodesk.Revit.DB.BoundingBoxXYZ");
        }
    }

    [Test]
    public async Task Paste_PathOfLinkedElement_OpensSameElement(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var link = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("RVT Links")[0];
        var linkedWall = desktop.Addin.Revit.Session.ActiveDocument.GetLinkedDocument(link).GetElements("Walls")[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, linkedWall);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        var copiedWall = CopiedObject.Create(window.OpenedObject!, desktop.GetService<RevitSession>());
        await desktop.Addin.OpenWindowAsync(desktop.Walls[1].Object);
        await window.WaitAsync(() => window.OpenedObject?.Element?.ElementId == desktop.Walls[1].Id, cancellationToken);
        await window.SearchAsync(copiedWall.Path!, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(copiedWall.Path).IsEqualTo($"{link.Id}.GetLinkDocument().{linkedWall.Id}");
            await Assert.That(copiedWall.Code?.Text).IsEqualTo($"((RevitLinkInstance)doc.GetElement(new ElementId({link.Id}))).GetLinkDocument().GetElement(new ElementId({linkedWall.Id}))");
            await Assert.That(window.OpenedObject!.Element!.DocumentId).IsEqualTo(linkedWall.Document.Id);
            await Assert.That(window.OpenedObject!.Element!.ElementId).IsEqualTo(linkedWall.Id);
        }
    }

    [Test]
    public async Task Copy_SharedParameterWithSameName_CopiesGuid(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.OpenParametersAsync(cancellationToken);
        var row = window.Members.Last(static row => row.Name == "Fire Compartment");
        row.Find();

        // Act
        var path = await window.Inspector.CreateCopyTextAsync(CopyFormat.Path);
        var code = await window.Inspector.CreateCopyTextAsync(CopyFormat.Code);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(path).IsEqualTo($"{desktop.Walls[0].Id}.Parameters[\"{row.Member.Guid}\"]");
            await Assert.That(code).IsEqualTo($"doc.GetElement(new ElementId({desktop.Walls[0].Id})).get_Parameter(new System.Guid(\"{row.Member.Guid}\"))");
        }
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    public async Task Paste_PathWithGuid_SelectsItsParameter(int position, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.OpenParametersAsync(cancellationToken);
        var path = window.Members.Where(static row => row.Name == "Fire Compartment").ElementAt(position).Path;

        // Act
        await window.SearchAsync($"{desktop.Walls[0].Id}.{path}", cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        var expectedText = desktop.Walls[0].Parameters.Where(static parameter => parameter.Name == "Fire Compartment").ElementAt(position).ValueText;
        var row = window.Inspector.CurrentStep!.SelectedRow as MemberRow;

        await Assert.That((row?.Path, row?.Text)).IsEqualTo((path, expectedText));
    }

    [Test]
    [Arguments("Parameters")]
    [Arguments("GetOrderedParameters()")]
    public async Task Copy_ParameterOfEachCollection_CopiesTextsOfItsElement(string member, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.AddTerminalProgram();
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.OpenParametersAsync(cancellationToken, member);
        window.GetMember("Unconnected Height").Find();

        // Act
        var texts = new List<string>();
        foreach (var format in window.Inspector.CurrentStep!.GetCopyFormats([]).Formats)
        {
            texts.Add($"{format}: {await window.Inspector.CreateCopyTextAsync(format)}");
        }

        // Assert
        var wallId = desktop.Walls[0].Id;
        var height = desktop.Walls[0].GetParameter("WALL_USER_HEIGHT_PARAM");
        var internalValue = ((SampleQuantity)height.Value!).InternalValue.ToString(CultureInfo.InvariantCulture);

        await Assert.That(texts).IsEquivalentTo(
        [
            $"Value: {height.ValueText}",
            "MemberName: Unconnected Height",
            $"NameAndValue: Unconnected Height: {height.ValueText}",
            $"Path: {wallId}.Parameters[\"WALL_USER_HEIGHT_PARAM\"]",
            $"Command: revitlookup get \"{wallId}.Parameters['WALL_USER_HEIGHT_PARAM']\"",
            $"Code: doc.GetElement(new ElementId({wallId})).get_Parameter(BuiltInParameter.WALL_USER_HEIGHT_PARAM)",
            $"Id: {wallId}",
            $"ObjectName: {desktop.Walls[0].Name}",
            $$"""
              Json: [
                  { "$path": "{{wallId}}", "Parameters[\"WALL_USER_HEIGHT_PARAM\"]": { "internalValue": {{internalValue}}, "text": "{{height.ValueText}}" } }
              ]
              """.ReplaceLineEndings()
        ], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Copy_Parameter_CopiesIdentifierOfApi(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.OpenParametersAsync(cancellationToken);
        window.GetMember("Length").Find();

        // Act
        var path = await window.Inspector.CreateCopyTextAsync(CopyFormat.Path);
        var code = await window.Inspector.CreateCopyTextAsync(CopyFormat.Code);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(path).IsEqualTo($"{desktop.Walls[0].Id}.Parameters[\"CURVE_ELEM_LENGTH\"]");
            await Assert.That(code).IsEqualTo($"doc.GetElement(new ElementId({desktop.Walls[0].Id})).get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH)");
        }
    }

    [Test]
    public async Task Copy_ItemOfEnumerator_CopiesCodeOfItsCollection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var room = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Rooms")[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, room);
        await window.SearchAsync($"{room.Id}.ClosedShell.GetEnumerator()", cancellationToken);
        await window.WaitAsync(() => window.Inspector.CurrentStep is ItemsStep { Rows.Count: > 0 }, cancellationToken);
        window.Inspector.CurrentStep!.SelectedRow = window.Inspector.CurrentStep!.Rows[0];

        // Act
        var code = await window.Inspector.CreateCopyTextAsync(CopyFormat.Code);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(code).IsEqualTo($"((Solid)((Autodesk.Revit.DB.Architecture.Room)doc.GetElement(new ElementId({room.Id}))).ClosedShell.Cast<object>().ElementAt(0))");
            await Assert.That(new RevitApiReference(2027).Compile([code!])).IsEmpty();
        }
    }

    [Test]
    [Arguments(Section.Model)]
    [Arguments(Section.Application)]
    public async Task Paste_PathOfApplication_OpensValue(Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(section);
        await window.WaitForRowsAsync(cancellationToken);

        // Act
        await window.SearchAsync("Application.VersionNumber", cancellationToken);
        await window.WaitAsync(() => window.Inspector.CurrentStep?.SelectedRow is MemberRow { IsUnread: false }, cancellationToken);

        // Assert
        var row = (MemberRow)window.Inspector.CurrentStep!.SelectedRow!;
        await Assert.That((row.Name, row.Text)).IsEqualTo(("VersionNumber", "2027"));
    }

    [Test]
    public async Task Paste_PathWithoutValue_ShowsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Act
        await window.SearchAsync($"{desktop.Walls[0].Id}.WallType.Missing", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Explorer.Runner.ErrorMessage).IsEqualTo("Only a part of the path exists in this model.");
            await Assert.That(window.Inspector.Path).IsEmpty();
            await Assert.That(window.Explorer.IsSearchOpen).IsTrue();
        }
    }

    [Test]
    public async Task Copy_JsonOfObjectWithItems_ContainsTheirNumber(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Members.Single(static row => row.Member.Name == "Geometry").OpenCommand.Execute(null);
        await window.WaitAsync(() => window.VisibleRows is [ItemRow { IsUnread: false }, ..], cancellationToken);
        var item = window.VisibleRows[0];
        window.Select(item.Name);

        // Act
        await window.OpenMenuAsync(window.FindListRow(item.Name), cancellationToken);
        window.ClickMenu("Copy");
        var text = await window.CopyAsync(() => window.ClickMenu("JSON"), cancellationToken);

        // Assert
        using var document = JsonDocument.Parse(text);
        var geometry = document.RootElement.EnumerateArray().Single();
        await Assert.That(geometry.GetProperty("$itemCount").GetInt32()).IsEqualTo(1).Because("the geometry of a wall has one solid");
    }

    [Test]
    public async Task Copy_JsonOfMembers_CopiesArrayOfCommandLine(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Select("Width");
        window.Click(window.FindListRow("Flipped"), RawInputModifiers.Control);

        // Act
        await window.OpenMenuAsync(window.FindListRow("Width"), cancellationToken);
        window.ClickMenu("Copy");
        var text = await window.CopyAsync(() => window.ClickMenu("JSON"), cancellationToken);

        // Assert
        using var document = JsonDocument.Parse(text);
        var wall = document.RootElement.EnumerateArray().Single();
        using (Assert.Multiple())
        {
            await Assert.That(wall.EnumerateObject().Select(field => field.Name)).IsEquivalentTo(["$path", "Flipped", "Width"], CollectionOrdering.Matching);
            await Assert.That(wall.GetProperty("$path").GetString()).IsEqualTo($"{desktop.Walls[0].Id}");
            await Assert.That(wall.GetProperty("Width").GetDouble()).IsEqualTo(GetWidth(desktop.Walls[0]));
        }
    }

    [Test]
    public async Task Create_ElementOfUnknownDocument_HasNeitherPathNorCode(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var wall = window.OpenedObject!;
        var otherWall = wall with { Element = new ElementReference { DocumentId = "d:9", ElementId = desktop.Walls[0].Id } };

        // Act
        var copiedWall = CopiedObject.Create(wall, desktop.GetService<RevitSession>());
        var copiedOtherWall = CopiedObject.Create(otherWall, desktop.GetService<RevitSession>());

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((copiedWall.Path, copiedWall.Code?.Text)).IsEqualTo(($"{desktop.Walls[0].Id}", $"doc.GetElement(new ElementId({desktop.Walls[0].Id}))"));
            await Assert.That((copiedOtherWall.Path, copiedOtherWall.Code)).IsEqualTo((null, null)).Because("the ID identifies another element in the active document");
            await Assert.That(ObjectClipboardFormatter.GetFormats([copiedOtherWall]).Formats).IsEquivalentTo([CopyFormat.Id, CopyFormat.ObjectName, CopyFormat.Json]);
        }
    }

    [Test]
    public async Task TryCancel_ActiveCopying_CancelsOnlyOnce(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [..desktop.Walls.Take(20)]);
        await SelectAllObjectsAsync(window, cancellationToken);
        var workspace = (WorkspaceViewModel)window.ViewModel.GetSection(window.ViewModel.Section);

        // Act
        var canceledBefore = workspace.TryCancel(SectionPart.Content);
        var copying = workspace.Inspector.CreateCopyTextAsync(CopyFormat.Json);
        var canceled = workspace.TryCancel(SectionPart.Content);
        var canceledAfter = workspace.TryCancel(SectionPart.Content);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((canceledBefore, canceled, canceledAfter)).IsEqualTo((false, true, false));
            await Assert.That(await copying).IsNull();
            await Assert.That(await window.Clipboard!.TryGetTextAsync()).IsNull();
        }
    }

    private static async Task SelectAllObjectsAsync(LookupWindow window, CancellationToken cancellationToken)
    {
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        await window.WaitAsync(() => window.Inspector.CurrentStep is ComparisonStep { Rows.Count: > 0, Table.Columns.Count: > 0 }, cancellationToken);
        window.ObjectTable.Focus();
        window.Press(PhysicalKey.A, RawInputModifiers.Control);
    }

    private static double GetWidth(SampleElement wall)
    {
        return ((Wall)wall.Object).Width;
    }
}
