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
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Rows;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Sessions;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Members.Filters;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class RootMembersTests
{
    /// <summary>
    ///     The number of the objects whose numbers a histogram shows.
    /// </summary>
    private const int SetSize = 20;

    [Test]
    [Arguments(false, new[] { "GetHashCode()", "GetType()", "ToString()" })]
    [Arguments(true, new[] { "Equals(object)", "GetHashCode()", "GetType()", "ToString()", "Equals(object, object)", "ReferenceEquals(object, object)" })]
    public async Task HasRootMembers_OneObject_ShowsFirstGroup(bool hasMethodsWithParameters, string[] expectedNames, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Inspector.MemberList.HasMethodsWithParameters = hasMethodsWithParameters;
        var previousNames = window.Members.Select(static member => member.Name).ToArray();
        var previousCount = GetMethodCount(window);

        // Act
        window.Inspector.MemberList.HasRootMembers = true;

        // Assert
        var rows = window.Inspector.CurrentStep!.Rows;
        using (Assert.Multiple())
        {
            await Assert.That(rows[0]).IsTypeOf<GroupRow>();
            await Assert.That(rows[0].Name).IsEqualTo("Object");
            await Assert.That(rows.Skip(1).TakeWhile(static row => row is MemberRow).Select(static row => row.Name)).IsEquivalentTo(expectedNames, CollectionOrdering.Matching);
            await Assert.That(window.Members.Skip(expectedNames.Length).Select(static member => member.Name)).IsEquivalentTo(previousNames, CollectionOrdering.Matching);
            await Assert.That(GetMethodCount(window) - previousCount).IsEqualTo(expectedNames.Length);
        }
    }

    [Test]
    [Arguments(1, 0)]
    [Arguments(1, 20)]
    [Arguments(3, 0)]
    [Arguments(3, 20)]
    public async Task HasRootMembers_SeveralChanges_ReadsValuesOnce(int objectCount, int delayMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, objectCount, cancellationToken);
        desktop.Addin.Revit.Settings = new EmulatorSettings { Delay = TimeSpan.FromMilliseconds(delayMilliseconds) };
        var requestCountBefore = desktop.Requests!.Count("inspection/readMembers");

        // Act
        window.Inspector.MemberList.HasRootMembers = true;
        await WaitForRootMembersAsync(window, cancellationToken);
        var requestCount = desktop.Requests.Count("inspection/readMembers");

        window.Inspector.MemberList.HasRootMembers = false;
        ConnectedDesktop.RunJobs();
        var groupWithoutFilter = window.Inspector.CurrentStep!.Rows[0].Name;

        window.Inspector.MemberList.HasRootMembers = true;
        ConnectedDesktop.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(requestCount).IsGreaterThan(requestCountBefore);
            await Assert.That(groupWithoutFilter).IsNotEqualTo("Object");
            await Assert.That(window.Inspector.CurrentStep!.Rows[0].Name).IsEqualTo("Object");
            await Assert.That(desktop.Requests.Count("inspection/readMembers")).IsEqualTo(requestCount);
        }
    }

    [Test]
    public async Task HasRootMembers_SetOfDifferentClasses_ShowsCommonMembersOfObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var door = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors")[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0], desktop.Walls[1], door);
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);

        // Act
        window.Inspector.MemberList.HasRootMembers = true;
        await WaitForRootMembersAsync(window, cancellationToken);

        // Assert
        var rows = window.Comparison.Rows;
        using (Assert.Multiple())
        {
            await Assert.That(rows[0].Name).IsEqualTo("Object");
            await Assert.That(rows.Skip(1).Take(4).Select(static row => row.Name)).IsEquivalentTo(["GetHashCode()", "GetType()", "ToString()", "Element"], CollectionOrdering.Matching);
            await Assert.That(window.GetComparedMemberRow("GetType()").Segments.Select(static segment => segment.Text)).IsEquivalentTo(["Autodesk.Revit.DB.Wall (2)", "Autodesk.Revit.DB.FamilyInstance (1)"], CollectionOrdering.Matching);
            await Assert.That(window.GetComparedMemberRow("GetType()").Values.Frequencies).All(static frequency => frequency.IsSame);
        }
    }

    [Test]
    [Arguments(0)]
    [Arguments(20)]
    public async Task GoBack_FilterChangedInPartOfSet_ShowsMembersOfObject(int delayMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, SetSize, cancellationToken);
        desktop.Addin.Revit.Settings = new EmulatorSettings { Delay = TimeSpan.FromMilliseconds(delayMilliseconds) };
        var segment = window.GetComparedMemberRow("Orientation").Segments[0];
        segment.FilterCommand.Execute(segment.Values);
        await window.WaitForSetAsync(segment.Values.ObjectCount, cancellationToken);
        window.Inspector.MemberList.HasRootMembers = true;
        await WaitForRootMembersAsync(window, cancellationToken);
        var groupInPart = window.Comparison.Rows[0].Name;

        // Act
        window.Inspector.GoBackCommand.Execute(null);
        await WaitForRootMembersAsync(window, cancellationToken);

        // Assert
        await Assert.That(groupInPart).IsEqualTo("Object");
        await Assert.That(window.Comparison.Rows[0].Name).IsEqualTo("Object");
        await Assert.That(window.Comparison.Comparison.ReadCount).IsEqualTo(SetSize);
    }

    [Test]
    public async Task HasRootMembers_SetOfClasses_ShowsNoMembersOfObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var door = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors")[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0], door);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);
        window.Inspector.MemberList.HasRootMembers = true;
        await WaitForRootMembersAsync(window, cancellationToken);

        // Act
        window.Comparison.OpenValues(window.GetComparedMemberRow("GetType()"), isNewWindow: false);
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep: ComparisonStep { Target: ValuesTarget, IsReading: false, HasContent: true } }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Comparison.Failure).IsNull();
            await Assert.That(window.Comparison.Comparison.ReadCount).IsEqualTo(2);
            await Assert.That(window.Comparison.Comparison.Members).DoesNotContain(static member => member.Key.DeclaringType == "System.Object");
        }
    }

    [Test]
    public async Task HasRootMembers_TableAndCharts_ShowHashCodeWithoutChart(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, SetSize, cancellationToken);
        window.Inspector.MemberList.HasRootMembers = true;
        await WaitForRootMembersAsync(window, cancellationToken);

        // Act
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        ConnectedDesktop.RunJobs();
        var columns = window.Comparison.Table.Columns.Select(static column => column.Name).ToArray();

        window.Inspector.Comparison.Layout = ComparisonLayout.Charts;
        ConnectedDesktop.RunJobs();
        var charts = window.Comparison.Charts;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(columns).Contains("GetHashCode()");
            await Assert.That(charts.Cards.Select(static card => card.Name)).DoesNotContain("GetHashCode()").And.IsNotEmpty();
            await Assert.That(charts.Measures.Select(static measure => measure.Name)).DoesNotContain(static name => name.Contains("GetHashCode", StringComparison.Ordinal));
            await Assert.That(charts.UniqueMembers).Contains("GetHashCode()");
        }
    }

    [Test]
    [Arguments(1)]
    [Arguments(3)]
    public async Task HasRootMembers_Search_FindsMemberOfObject(int objectCount, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, objectCount, cancellationToken);
        var step = window.Inspector.CurrentStep!;
        step.SearchText = "GetHashCode";
        var rowsWithoutFilter = step.Rows.ToArray();

        // Act
        window.Inspector.MemberList.HasRootMembers = true;
        await WaitForRootMembersAsync(window, cancellationToken);

        // Assert
        await Assert.That(rowsWithoutFilter).IsEmpty();
        await Assert.That(step.Rows.Select(static row => row.Name)).IsEquivalentTo(["Object", "GetHashCode()"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Copy_MemberOfObject_CreatesPathAndCode(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, objectCount: 1, cancellationToken);
        window.Inspector.MemberList.HasRootMembers = true;
        await WaitForRootMembersAsync(window, cancellationToken);

        // Act
        window.Inspector.CurrentStep!.SelectedRow = window.GetMember("ToString()");
        var value = await window.Inspector.CreateCopyTextAsync(CopyFormat.Value);
        var path = await window.Inspector.CreateCopyTextAsync(CopyFormat.Path);
        var code = await window.Inspector.CreateCopyTextAsync(CopyFormat.Code);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(value).IsEqualTo("Autodesk.Revit.DB.Wall");
            await Assert.That(path).IsEqualTo($"{desktop.Walls[0].Id}.ToString");
            await Assert.That(code).EndsWith(".ToString()");
        }
    }

    private static async Task<LookupWindow> OpenAsync(ConnectedDesktop desktop, int objectCount, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(objectCount)]);
        await (objectCount == 1 ? window.WaitForSummaryAsync(cancellationToken) : window.WaitForSetAsync(objectCount, cancellationToken));

        return window;
    }

    private static async Task WaitForRootMembersAsync(LookupWindow window, CancellationToken cancellationToken)
    {
        await window.WaitAsync(() => window.Inspector.CurrentStep switch
        {
            MembersStep step => step.Rows.OfType<MemberRow>().Where(static member => member.Key.DeclaringType == "System.Object").All(static member => member.Member.State is not MemberState.Pending),
            ComparisonStep { IsReading: false } step => step.Comparison.Filter.IncludeRootMembers,
            _ => false
        }, cancellationToken);

        ConnectedDesktop.RunJobs();
    }

    private static int GetMethodCount(LookupWindow window)
    {
        return window.Inspector.MemberList.Kinds.Single(static kind => kind.Kind is MemberKind.Method).Count!.Value;
    }
}
