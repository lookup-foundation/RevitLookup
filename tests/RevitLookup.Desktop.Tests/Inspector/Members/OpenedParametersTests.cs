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

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Editing;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Members;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class OpenedParametersTests
{
    [Test]
    [Arguments("Parameters", 29)]
    [Arguments("ParametersMap", 29)]
    [Arguments("GetOrderedParameters()", 17)]
    public async Task Open_MemberWithParameters_ShowsTheirValues(string member, int expectedCount, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);

        // Act
        await window.OpenParametersAsync(cancellationToken, member);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Members).Count().IsEqualTo(expectedCount);
            await Assert.That(window.GetMember("Unconnected Height").Text).IsEqualTo(GetHeight(desktop.Walls[0]).ValueText);
            await Assert.That(window.Inspector.CurrentStep!.Rows.OfType<GroupRow>().First().Name).IsEqualTo("Constraints");
            await Assert.That(window.Inspector.CurrentStep!.CountText).IsEqualTo($"{expectedCount} parameters");
            await Assert.That(window.Inspector.Path.Select(static step => step.Target.Name)).IsEquivalentTo([$"Wall {desktop.Walls[0].Id}", $"{member} ({expectedCount})"], CollectionOrdering.Matching);
            await Assert.That(window.FindVisible<ComboBox>()).IsEmpty().Because("the list has members of one kind");
        }
    }

    [Test]
    public async Task Refresh_DeletedElement_ShowsNoNumberUntilUndo(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.OpenParametersAsync(cancellationToken, "GetOrderedParameters()");
        var step = window.Inspector.CurrentStep!;
        var countTexts = new List<string>();
        step.PropertyChanged += (_, eventArgs) =>
        {
            if (eventArgs.PropertyName is nameof(InspectorStep.CountText))
            {
                countTexts.Add(step.CountText);
            }
        };

        // Act
        EmulatedEditing.Delete(desktop.Addin.Revit, [desktop.Walls[0]]);
        step.Refresh();
        await window.WaitAsync(() => step.Failure is not null, cancellationToken);
        desktop.Addin.Revit.Undo();
        step.Refresh();
        await window.WaitAsync(() => step is { Failure: null, IsLoading: false }, cancellationToken);

        // Assert
        await Assert.That(countTexts.Distinct()).IsEquivalentTo(["", "17 parameters"], CollectionOrdering.Matching);
        await Assert.That(step.CountText).IsEqualTo("17 parameters");
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Open_ParameterByKeyOrDoubleClick_OpensItsValue(bool isKey, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        OpenRow("Parameters");
        await window.WaitAsync(() => window.Inspector.CurrentStep is MembersStep { HasKinds: false }, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);
        OpenRow("Base Constraint");
        await window.WaitAsync(() => window.Inspector.Path.Count == 3, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Inspector.Path.Select(static step => step.Target.Name)).IsEquivalentTo([$"Wall {desktop.Walls[0].Id}", "Parameters (29)", "Base Constraint"], CollectionOrdering.Matching);
            await Assert.That(window.Members.Select(static member => member.Name)).Contains("Elevation");
        }

        void OpenRow(string name)
        {
            window.GetMember(name).Find();
            ConnectedDesktop.Settle();

            if (isKey)
            {
                window.Select(name);
                window.Press(PhysicalKey.Enter);
                return;
            }

            var place = window.GetPlace(window.FindListRow(name));
            var point = place.Center.WithX(place.X + 80);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            ConnectedDesktop.Settle();
        }
    }

    [Test]
    public async Task Paste_PathOfParameter_OpensListAndSelectsIt(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[1]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        await window.SearchAsync($"{desktop.Walls[0].Id}.Parameters[\"ALL_MODEL_MARK\"]", cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Inspector.Path.Select(static step => step.Target.Name)).IsEquivalentTo([$"Wall {desktop.Walls[0].Id}", "Parameters (29)"], CollectionOrdering.Matching);
            await Assert.That((window.Inspector.CurrentStep!.SelectedRow as MemberRow)?.Path).IsEqualTo("Parameters[\"ALL_MODEL_MARK\"]");
        }
    }

    [Test]
    [Arguments("unconnected")]
    [Arguments("wall_user_height_param")]
    public async Task SearchText_NameOrIdentifier_FindsParameter(string searchText, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.OpenParametersAsync(cancellationToken);

        // Act
        window.Inspector.CurrentStep!.SearchText = searchText;
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.Members.Select(static member => member.Name)).IsEquivalentTo(["Unconnected Height"]);
    }

    [Test]
    public async Task SearchText_Value_FindsParameter(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.OpenParametersAsync(cancellationToken);

        // Act
        window.Inspector.CurrentStep!.SearchText = GetHeight(desktop.Walls[0]).ValueText!;
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.Members.Select(static member => member.Name)).IsEquivalentTo(["Unconnected Height"]);
    }

    [Test]
    [Arguments(false, "Area", "Volume")]
    [Arguments(true, "Volume", "Area")]
    public async Task IsAlphabetical_Parameters_ShowsThemInOneGroup(bool isReversed, string expectedFirst, string expectedLast, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.OpenParametersAsync(cancellationToken);

        // Act
        window.Inspector.Options.IsAlphabetical = true;
        window.Inspector.Options.IsReversed = isReversed;
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.Inspector.CurrentStep!.Rows.OfType<GroupRow>().Select(static group => group.Name)).IsEquivalentTo(["Parameters"]);
        await Assert.That((window.Members[0].Name, window.Members[^1].Name)).IsEqualTo((expectedFirst, expectedLast));
    }

    [Test]
    [Arguments("Walls", 1)]
    [Arguments("Doors", 0)]
    public async Task TogglePin_ParameterOfWall_ShowsItFirstForEachElement(string category, int position, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var nextElement = desktop.Addin.Revit.Session.Document!.GetElements(category)[position];
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.OpenParametersAsync(cancellationToken);

        // Act
        window.GetMember("Mark").TogglePinCommand.Execute(null);
        window.Inspector.GoBackCommand.Execute(null);
        await window.WaitForMembersAsync(cancellationToken);
        var firstRowsOfWall = GetFirstRows();
        desktop.Addin.Session.RequestWindow([nextElement]);
        await window.WaitAsync(() => window.OpenedObject?.Element?.ElementId == nextElement.Id, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);
        var firstRowsOfNextElement = GetFirstRows();
        window.GetMember("Mark").TogglePinCommand.Execute(null);
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(firstRowsOfWall).IsEquivalentTo(["Pinned", "Mark"], CollectionOrdering.Matching);
            await Assert.That(firstRowsOfNextElement).IsEquivalentTo(["Pinned", "Mark"], CollectionOrdering.Matching);
            await Assert.That(window.Members.Where(static member => member.IsParameter)).IsEmpty();
        }

        string[] GetFirstRows() => [.. window.Inspector.CurrentStep!.Rows.Take(2).Select(static row => row.Name)];
    }

    [Test]
    public async Task Refresh_ChangedParameter_ShowsNewValueInSameList(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.OpenParametersAsync(cancellationToken);
        window.GetMember("Mark").Find();
        SampleParameter.Find(desktop.Walls[0].Parameters, "ALL_MODEL_MARK")!.Value = "W-1";

        // Act
        window.Press(PhysicalKey.F5);
        await window.WaitAsync(() => window.GetMember("Mark").Text == "W-1", cancellationToken);

        // Assert
        await Assert.That(window.Members).Count().IsEqualTo(29);
        await Assert.That(window.Inspector.CurrentStep!.SelectedRow?.Name).IsEqualTo("Mark");
    }

    [Test]
    public async Task Open_NewWindow_ShowsParametersInOtherWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.GetMember("Parameters").Find();
        ConnectedDesktop.Settle();
        window.Select("Parameters");

        // Act
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        await window.WaitAsync(() => desktop.Windows.Count == 2 && desktop.Windows[1].Inspector.CurrentStep is MembersStep { HasKinds: false }, cancellationToken);
        await desktop.Windows[1].WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(desktop.Windows[1].GetMember("Unconnected Height").Text).IsEqualTo(GetHeight(desktop.Walls[0]).ValueText);
            await Assert.That(window.Inspector.Path).HasSingleItem();
        }
    }

    [Test]
    public async Task Open_ParametersOfTwoElements_ShowsObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var parameters = desktop.Walls.Take(2).Select(static SampleObject (wall) => SampleParameter.Find(wall.Parameters, "CURVE_ELEM_LENGTH")!).ToArray();
        desktop.Walls[0].Write("Parameters", new SampleCollection(parameters.Length, () => parameters));
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        window.GetMember("Parameters").OpenCommand.Execute(null);
        await window.WaitAsync(() => window.Inspector.CurrentStep is ItemsStep && window.VisibleRows.OfType<ItemRow>().Count(static item => !item.IsUnread) == 2, cancellationToken);

        // Assert
        await Assert.That(window.VisibleRows.Select(static row => row.Name)).IsEquivalentTo(["Length", "Length"]);
    }

    [Test]
    public async Task GoBack_Parameters_ReleasesTheirObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var openObjects = desktop.GetService<OpenObjects>();
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        await window.WaitAsync(() => window.Explorer.Tree.SelectedRows.Count > 0, cancellationToken);
        var countOfWall = openObjects.Count;

        // Act
        await window.OpenParametersAsync(cancellationToken);
        var countOfParameters = openObjects.Count;
        window.Inspector.GoBackCommand.Execute(null);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(countOfParameters).IsGreaterThan(countOfWall);
        await Assert.That(openObjects.Count).IsEqualTo(countOfWall);
    }

    private static SampleParameter GetHeight(SampleElement wall)
    {
        return SampleParameter.Find(wall.Parameters, "WALL_USER_HEIGHT_PARAM")!;
    }
}
