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

using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Parameters;
using RevitLookup.Playground.Revit.Model.Sessions;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class OpenedValuesTests
{
    private const int DoorCount = 22;

    [Test]
    [Arguments("Parameters")]
    [Arguments("GetOrderedParameters()")]
    public async Task Open_ParametersOfSet_ComparesParametersOfAllElements(string member, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var doors = GetDoors(desktop);
        foreach (var door in doors.Take(5))
        {
            desktop.Change(door, GetComments(door).Key, "Hey");
        }

        var window = await desktop.RequestWindowAsync(cancellationToken, doors);
        await window.WaitForSetAsync(DoorCount, cancellationToken);

        // Act
        await OpenAsync(window, member, DoorCount, cancellationToken);

        // Assert
        var parameters = window.Comparison.Rows.OfType<ComparedMemberRow>().ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(window.Inspector.Path.Select(static step => step.Target.Name)).IsEquivalentTo([$"{DoorCount} objects", member], CollectionOrdering.Matching);
            await Assert.That(parameters).IsNotEmpty().And.All(static parameter => parameter.IsParameter);
            await Assert.That(window.Comparison.CountText).IsEqualTo($"{parameters.Length} parameters");
            await Assert.That(window.Comparison.Overview.Signature).EndsWith($"Element.{member}").Because("the objects of the set aren't the parameters");
        }
    }

    [Test]
    public async Task Open_ParametersDuringRefresh_ReadsChangedValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider(), isDirect: true);
        var doors = GetDoors(desktop);
        var window = await desktop.RequestWindowAsync(cancellationToken, doors);
        await window.WaitForSetAsync(DoorCount, cancellationToken);
        foreach (var door in doors)
        {
            desktop.Change(door, GetComments(door).Key, "Checked");
        }

        DirectRequests.Current!.Duration = TimeSpan.FromSeconds(10);
        window.Inspector.RefreshCommand.Execute(null);
        ConnectedDesktop.RunJobs();
        DirectRequests.Current.Duration = TimeSpan.Zero;

        // Act
        await OpenAsync(window, "Parameters", DoorCount, cancellationToken);

        // Assert
        await Assert.That(window.GetComparedMemberRow("Comments").Values.Frequencies.Select(static frequency => frequency.Text!)).IsEquivalentTo(["Checked"]);
    }

    [Test]
    public async Task Edit_ParameterOfSet_ChangesAllElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var doors = GetDoors(desktop);
        var window = await desktop.RequestWindowAsync(cancellationToken, doors);
        await window.WaitForSetAsync(DoorCount, cancellationToken);
        await OpenAsync(window, "Parameters", DoorCount, cancellationToken);
        var comments = window.GetComparedMemberRow("Comments");

        // Act
        await window.Inspector.EditValueCommand.ExecuteAsync(comments);
        comments.Editor!.Text = "Checked";
        await comments.Editor.CommitAsync();

        // Assert
        await Assert.That(doors.Select(static door => GetComments(door).ValueText)).All(static text => text == "Checked");
    }

    [Test]
    [Arguments(ComparisonLayout.Table)]
    [Arguments(ComparisonLayout.Charts)]
    public async Task ChangeLayout_ParametersOfSet_ShowsOnlyParameters(ComparisonLayout layout, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(10)]);
        window.Resize(width: 1400, height: 900);
        await window.WaitForSetAsync(objectCount: 10, cancellationToken);
        await OpenAsync(window, "Parameters", objectCount: 10, cancellationToken);
        var requestCount = desktop.Requests!.Count("inspection/readMembers");

        // Act
        window.Inspector.Comparison.Layout = layout;
        ConnectedDesktop.RunJobs();

        // Assert
        var members = layout is ComparisonLayout.Table ? window.Comparison.Table.Columns : [.. window.Comparison.Charts.Cards.Select(static card => card.Member).OfType<ComparedMemberRow>()];
        using (Assert.Multiple())
        {
            await Assert.That(members).IsNotEmpty().And.All(static member => member.IsParameter);
            await Assert.That(desktop.Requests!.Count("inspection/readMembers")).IsEqualTo(requestCount).Because("the set already contains the values");
        }
    }

    [Test]
    public async Task Open_LocationOfSet_ComparesLocationsOfAllElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetDoors(desktop));
        await window.WaitForSetAsync(DoorCount, cancellationToken);

        // Act
        await OpenAsync(window, "Location", DoorCount, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(Enumerable.Range(0, DoorCount).Select(index => window.Comparison.Comparison.GetObject(index)!.Type).Distinct()).IsEquivalentTo(["Autodesk.Revit.DB.LocationPoint"]);
            await Assert.That(window.GetComparedMemberRow("Point").Values.IsDifferent).IsTrue();
            await Assert.That(window.Comparison.Target.Name).IsEqualTo($"Location ({DoorCount})");
            await Assert.That(window.Comparison.CountText).IsEmpty().Because("the list of the kinds shows the number of the members");
        }
    }

    [Test]
    [Arguments("Category", "BuiltInCategory")]
    [Arguments("Document", "PathName")]
    public async Task Open_SameObjectOfSet_OpensObjectItself(string member, string expectedMember, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetDoors(desktop));
        await window.WaitForSetAsync(DoorCount, cancellationToken);
        var row = window.GetComparedMemberRow(member);

        // Act
        row.OpenCommand.Execute(null);
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep: MembersStep { HasContent: true } }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(row.Values.HasOneValue).IsTrue();
            await Assert.That(window.Members.Select(static found => found.Name)).Contains(expectedMember);
        }
    }

    [Test]
    public async Task Open_ObjectOfInactiveDocument_PreservesDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var doors = GetDoors(desktop);
        desktop.Addin.Revit.OpenDocument(ModelSize.Medium);
        var window = await desktop.RequestWindowAsync(cancellationToken, doors);
        await window.WaitForSetAsync(DoorCount, cancellationToken);

        // Act
        window.GetComparedMemberRow("Category").OpenCommand.Execute(null);
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep: MembersStep { HasContent: true } }, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.CurrentStep!.DocumentId).IsEqualTo(doors[0].Document.Id).Because("the window opens the values of the category from this document");
    }

    [Test]
    public async Task Open_CollectionsOfSet_ShowsEachItemOnce(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Walls.Take(10).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, walls);
        await window.WaitForSetAsync(walls.Length, cancellationToken);
        var expectedIds = walls.SelectMany(wall => desktop.Addin.Revit.Session.ActiveDocument!.GetOpenings(wall)).Select(static insert => insert.Id).Distinct().ToArray();

        // Act
        window.GetComparedMemberRow("FindInserts()").OpenCommand.Execute(null);
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep: ItemsStep { HasContent: true, Rows.Count: > 0 } step } && step.Rows.All(static row => row is ItemRow { Item: not null }), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Inspector.CurrentStep!.Rows.OfType<ItemRow>().Select(static row => row.Item!.Element!.ElementId)).IsEquivalentTo(expectedIds);
            await Assert.That(window.Inspector.CurrentStep!.Target.Name).IsEqualTo($"FindInserts() ({expectedIds.Length})");
            await Assert.That(window.Inspector.Details.Content!.Title).IsEqualTo($"FindInserts() ({expectedIds.Length})");
        }
    }

    [Test]
    public async Task Open_SlowCollectionsOfSet_ShowsNumberOfReadObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Walls.Take(10).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, walls);
        await window.WaitForSetAsync(walls.Length, cancellationToken);
        desktop.Addin.Revit.Settings = new EmulatorSettings { MemberDelay = new SlowMembers(ObjectReader.TimeSlice, "FindInserts") };
        var statuses = new List<string>();

        // Act
        window.GetComparedMemberRow("FindInserts()").OpenCommand.Execute(null);
        await window.WaitAsync(() =>
        {
            if (window.Inspector.RequestedPath[^1] is ItemsStep { Status.Length: > 0 } step)
            {
                statuses.Add(step.Status);
            }

            return window.Inspector.CurrentStep is ItemsStep { Rows.Count: > 0 };
        }, cancellationToken);

        // Assert
        await Assert.That(statuses).Contains(static status => status.EndsWith(" objects read", StringComparison.Ordinal));
    }

    private static SampleElement[] GetDoors(ConnectedDesktop desktop)
    {
        return [.. desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors").Take(DoorCount)];
    }

    private static SampleParameter GetComments(SampleElement element)
    {
        return element.Parameters.Single(static parameter => parameter.Name == "Comments");
    }

    private static async Task OpenAsync(LookupWindow window, string member, int objectCount, CancellationToken cancellationToken)
    {
        var previousStep = window.Comparison;
        window.GetComparedMemberRow(member).OpenCommand.Execute(null);
        await window.WaitAsync(() => window.Inspector.CurrentStep != previousStep, cancellationToken);
        await window.WaitForSetAsync(objectCount, cancellationToken);
    }
}
