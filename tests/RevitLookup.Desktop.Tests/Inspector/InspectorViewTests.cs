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

using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Editing;
using RevitLookup.Playground.Revit.Model.Elements;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class InspectorViewTests
{
    private static readonly TimeSpan SlowMemberDuration = TimeSpan.FromSeconds(10);

    [Test]
    [Arguments(false, new[] { "Element", "HostObject", "Wall" })]
    [Arguments(true, new[] { "Wall", "HostObject", "Element" })]
    public async Task Open_Wall_ShowsMembersInGroupsOfTheirClasses(bool isReversed, string[] expectedGroups, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        window.Inspector.Options.IsReversed = isReversed;
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        var groups = window.Inspector.CurrentStep!.Rows.OfType<GroupRow>().Select(group => group.Name);
        var membersOfWall = window.Members.Where(member => member.Declaration.DeclaringType == "Autodesk.Revit.DB.Wall").Take(3).Select(member => member.Name);

        using (Assert.Multiple())
        {
            await Assert.That(groups).IsEquivalentTo(expectedGroups, CollectionOrdering.Matching);
            await Assert.That(membersOfWall).IsEquivalentTo(["CrossSection", "CurtainGrid", "Flipped"], CollectionOrdering.Matching);
            await Assert.That(window.OpenedObject!.Type).IsEqualTo("Autodesk.Revit.DB.Wall");
            await Assert.That(window.FindVisible<Skeleton>()).DoesNotContain(static bar => bar.FindAncestorOfType<RowListView>() is not null);
        }
    }

    [Test]
    public async Task Open_ParametersOfWall_ArrangesThemInGroupsOfRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        await window.OpenParametersAsync(cancellationToken);

        // Assert
        var rows = window.Inspector.CurrentStep!.Rows;
        var dimensions = rows.SkipWhile(static row => row is not GroupRow { Name: "Dimensions" }).Skip(1).TakeWhile(static row => row is MemberRow).Select(static row => row.Name);

        using (Assert.Multiple())
        {
            await Assert.That(rows.OfType<GroupRow>().Select(static group => group.Name)).IsEquivalentTo(["Constraints", "Construction", "Structural", "Dimensions", "Identity Data", "IFC Parameters", "Other"], CollectionOrdering.Matching);
            await Assert.That(dimensions).IsEquivalentTo(["Area", "Length", "Volume"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Open_VisibleMemberTakesTenSeconds_ShowsValuesOfPropertiesBefore(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new DelayTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        SlowDown(desktop, "GetHostWallId");

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitAsync(() => window.VisibleRows.OfType<MemberRow>().Count(member => !member.IsUnread) > 10, cancellationToken);

        // Assert
        var visibleProperties = window.VisibleRows.OfType<MemberRow>().Where(member => member.Key.Kind is MemberKind.Property).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(visibleProperties).IsNotEmpty();
            await Assert.That(visibleProperties).All(member => !member.IsPending);
            await Assert.That(window.GetMember("GetHostWallId()").IsPending).IsTrue();
        }

        await window.WaitAsync(() => timeProvider.HasStarted(SlowMemberDuration), cancellationToken);
        timeProvider.Advance(SlowMemberDuration);
        await window.WaitForMembersAsync(cancellationToken);
        await Assert.That(window.GetMember("GetHostWallId()").IsPending).IsFalse();
    }

    [Test]
    public async Task Open_FirstMethodTakesTenSeconds_ShowsValuesOfNextPropertiesBefore(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.GetMember("GetHostWallId()").TogglePinCommand.Execute(null);
        desktop.RecordFastReadings(window);
        SlowDown(desktop, "GetHostWallId");

        // Act
        await desktop.Addin.OpenWindowAsync([GetWalls(desktop)[1].Object]);
        await window.WaitAsync(() => window.IsReplacing, cancellationToken);
        timeProvider.Advance(InspectorViewModel.ReplacementDelay);
        await window.WaitAsync(() => !window.IsReplacing && window.Members.Count > 1 && !window.Members[1].IsUnread, cancellationToken);

        // Assert
        await Assert.That(window.Members[0].Name).IsEqualTo("GetHostWallId()");
        await Assert.That(window.Members[0].IsPending).IsTrue();
    }

    [Test]
    [Arguments(1)]
    [Arguments(60)]
    public async Task Open_KnownMemberTakesTenSeconds_ShowsAllOtherValuesBefore(int methodMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        SlowDown(desktop, "Flipped");
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitAsync(() => desktop.Addin.Revit.Session.IsWaiting, cancellationToken);
        await window.WaitAsync(() =>
        {
            timeProvider.Advance(TimeSpan.FromSeconds(10));

            return window.Members.All(member => !member.IsUnread);
        }, cancellationToken);
        var memberTimes = desktop.GetService<MemberTimes>();
        foreach (var member in window.Members.Where(static member => member.Name != "Flipped"))
        {
            // The computer of the test can delay the reading of each member
            memberTimes.Record(member.Key, member.Key.Kind is MemberKind.Method ? methodMilliseconds : 1);
        }

        // Act
        await desktop.Addin.OpenWindowAsync([GetWalls(desktop)[1].Object]);
        await window.WaitAsync(() => window.OpenedObject?.Element?.ElementId == GetWalls(desktop)[1].Id && window.Members.Count(member => member.IsUnread) == 1, cancellationToken);

        // Assert
        await Assert.That(window.Members.Single(member => member.IsUnread).Name).IsEqualTo("Flipped");
    }

    [Test]
    public async Task Open_HiddenMemberTakesTenSeconds_ShowsVisibleValuesBefore(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        window.Resize(width: 1200, height: 700);
        await window.WaitForMembersAsync(cancellationToken);
        var previousMembers = window.Members;
        desktop.RecordFastReadings(window);
        SlowDown(desktop, "Width");

        // Act
        await desktop.Addin.OpenWindowAsync([GetWalls(desktop)[1].Object]);
        await window.WaitAsync(() => window.IsReplacing, cancellationToken);
        timeProvider.Advance(InspectorViewModel.ReplacementDelay);
        await window.WaitAsync(() => !window.IsReplacing && window.Members[0] != previousMembers[0] && window.VisibleRows.Take(window.Inspector.VisibleRowCount).OfType<MemberRow>().All(member => !member.IsUnread), cancellationToken);

        // Assert
        var visibleMembers = window.VisibleRows.Take(window.Inspector.VisibleRowCount).OfType<MemberRow>().ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(visibleMembers.Select(member => member.Name)).Contains("AssemblyInstanceId");
            await Assert.That(visibleMembers.Select(member => member.Name)).DoesNotContain("Width");
            await Assert.That(window.GetMember("Width").IsUnread).IsTrue();
        }
    }

    [Test]
    public async Task Open_MemberThrows_ShowsTypeOfExceptionAndOtherValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var duct = GetRoundDuct(desktop);

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, duct);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        var badge = window.FindListRow("Width").FindVisible<Badge>().Single();

        using (Assert.Multiple())
        {
            await Assert.That(badge.Content).IsEqualTo("InvalidOperationException");
            await Assert.That(ToolTip.GetTip(badge)).IsEqualTo("The MEP curve's shape is not rectangular.");
            await Assert.That(window.FindListRow("DuctType").FindVisible<TextBlock>().Select(text => text.Text)).Contains($"{duct.ElementType!.Name}, ID{duct.ElementType.Id}");
        }
    }

    [Test]
    public async Task Open_FirstObjectOfType_ShowsMembersThatDescriptorReads(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Members.Select(member => member.Member.Name)).Contains("Geometry").And.Contains("GetDependentElements").Because("a descriptor supplies the arguments");
            await Assert.That(window.Members.Select(member => member.Member.Name)).DoesNotContain("IsWrappingAtLocationAllowed").Because("the method requires an argument of a person");
        }
    }

    [Test]
    public async Task Open_CollectionOfFiveThousandItems_ShowsScrollBarForAllRows(CancellationToken cancellationToken)
    {
        // Arrange
        const int itemCount = 5_000;
        const double rowHeight = 32;
        const double listPadding = 4;

        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, CreateObjectWithItems(CreateTexts(itemCount)));
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        window.GetMember("Items").OpenCommand.Execute(null);
        await window.WaitAsync(() => window.Inspector.CurrentStep is ItemsStep && window.VisibleRows.OfType<ItemRow>().Any() && window.VisibleRows.OfType<ItemRow>().All(item => !item.IsUnread), cancellationToken);
        var scrollViewer = window.RowList.FindVisible<ScrollViewer>().First();
        var firstNames = window.VisibleRows.Take(2).Select(row => row.Name).ToArray();

        scrollViewer.ScrollToEnd();
        await window.WaitAsync(() => window.VisibleRows is [.., ItemRow { IsUnread: false }], cancellationToken);

        // Assert
        var items = window.Inspector.CurrentStep!.Rows.Cast<ItemRow>().ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(scrollViewer.Extent.Height).IsEqualTo(itemCount * rowHeight + 2 * listPadding);
            await Assert.That(firstNames).IsEquivalentTo(["[0]", "[1]"], CollectionOrdering.Matching);
            await Assert.That(window.VisibleRows[^1].Name).IsEqualTo("[4999]");
            await Assert.That(items.Count(item => !item.IsUnread)).IsLessThan(200).Because("the list reads only the visible items");
        }
    }

    [Test]
    public async Task Search_Collection_ReadsAllItemsAndFindsLastOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, CreateObjectWithItems(CreateTexts(5_000)));
        await window.WaitForMembersAsync(cancellationToken);
        window.GetMember("Items").OpenCommand.Execute(null);
        await window.WaitAsync(() => window.Inspector.CurrentStep is ItemsStep && window.VisibleRows.OfType<ItemRow>().Any(), cancellationToken);

        // Act
        window.Inspector.CurrentStep!.SearchText = "element 5000";
        await window.WaitAsync(() => window.Inspector.CurrentStep!.Rows.Count > 0 && window.Inspector.CurrentStep!.Status.Length == 0, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.CurrentStep!.Rows.Select(row => row.Name)).IsEquivalentTo(["[4999]"]);
    }

    [Test]
    public async Task Refresh_ModelChanged_ReadsOutdatedRowsAgain(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = GetWalls(desktop)[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        desktop.Change(wall, "Flipped", value: false);
        await window.WaitAsync(() => window.Inspector.CurrentStep!.IsOutdated, cancellationToken);
        var textBeforeRefresh = window.GetMember("Flipped").Text;

        window.Press(PhysicalKey.F5);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(textBeforeRefresh).IsEqualTo("true");
            await Assert.That(window.Inspector.CurrentStep!.IsOutdated).IsFalse();
            await Assert.That(window.GetMember("Flipped").Text).IsEqualTo("false");
            await Assert.That(window.GetMember("Flipped").PreviousText).IsEqualTo("true");
            await Assert.That(window.GetMember("Width").PreviousText).IsNull();
        }
    }

    [Test]
    public async Task Refresh_FirstMemberTakesTenSeconds_ShowsVisibleValuesAtEndOfListBefore(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.RowList.FindVisible<ScrollViewer>().First().ScrollToEnd();
        ConnectedDesktop.Settle();
        desktop.RecordFastReadings(window);
        SlowDown(desktop, "AssemblyInstanceId");

        // Act
        window.Press(PhysicalKey.F5);
        await window.WaitAsync(() => window.VisibleRows.OfType<MemberRow>().All(member => !member.IsUnread), cancellationToken);

        // Assert
        await Assert.That(window.VisibleRows[^1]).IsEqualTo(window.Inspector.CurrentStep!.Rows[^1]);
        await Assert.That(window.GetMember("AssemblyInstanceId").IsUnread).IsTrue();
    }

    [Test]
    public async Task Scroll_SlowMembers_ShowsVisibleValuesBeforeHiddenSlowOne(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new DelayTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        desktop.Addin.Revit.Session.MemberDelay = new SlowMembers(SlowMemberDuration, "AssemblyInstanceId", "GetMaterialArea");
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        window.Resize(width: 1200, height: 700);
        await window.WaitAsync(() => timeProvider.HasStarted(SlowMemberDuration), cancellationToken);

        // Act
        window.RowList.FindVisible<ScrollViewer>().First().ScrollToEnd();
        ConnectedDesktop.Settle();
        timeProvider.Advance(SlowMemberDuration);
        await window.WaitAsync(() => window.VisibleRows.OfType<MemberRow>().All(member => !member.IsUnread), cancellationToken);

        // Assert
        await Assert.That(window.VisibleRows[^1]).IsEqualTo(window.Inspector.CurrentStep!.Rows[^1]);
        await Assert.That(window.GetMember("AssemblyInstanceId").IsUnread).IsTrue();
    }

    [Test]
    public async Task Open_OtherObject_CancelsReadingOfPreviousOne(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new DelayTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var document = await desktop.GetService<ObjectReader>().OpenAsync("Document", documentId: null, cancellationToken);
        SlowDown(desktop, "AssemblyInstanceId");
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitAsync(() => timeProvider.HasStarted(SlowMemberDuration), cancellationToken);
        var previousMembers = window.Members;

        // Act
        window.Inspector.Open([document.ObjectId]);
        await window.WaitAsync(() => window.IsReplacing, cancellationToken);
        timeProvider.Advance(SlowMemberDuration);
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep: MembersStep { InspectedObject.Type: "Autodesk.Revit.DB.Document" } } && window.Members.All(member => !member.IsUnread), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Members.Select(member => member.Name)).Contains("Title");
            await Assert.That(previousMembers.Single(member => member.Name == "AssemblyInstanceId").IsUnread).IsTrue().Because("the canceled request can't change a row");
            await Assert.That(previousMembers.Single(member => member.Name == "Width").IsUnread).IsTrue();
        }
    }

    [Test]
    public async Task Open_ClickOnValue_AddsStepAndBreadcrumbReturns(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = GetWalls(desktop)[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        window.Click(window.FindListRow("WallType").FindVisible<Button>().First(button => button.Command == window.GetMember("WallType").OpenCommand));
        await window.WaitForMembersAsync(cancellationToken);
        var openedType = window.OpenedObject!.Type;
        var path = window.Inspector.Path.Select(step => step.Target.Name).ToArray();

        window.Click(window.FindVisible<TextBlock>().First(text => text.Text == $"Wall {wall.Id}"));
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(openedType).IsEqualTo("Autodesk.Revit.DB.WallType");
            await Assert.That(path).IsEquivalentTo([$"Wall {wall.Id}", "WallType"], CollectionOrdering.Matching);
            await Assert.That(window.OpenedObject!.Type).IsEqualTo("Autodesk.Revit.DB.Wall");
            await Assert.That(window.Inspector.HasPath).IsFalse();
            await Assert.That(window.Inspector.CurrentStep!.SelectedRow).IsEqualTo(window.GetMember("WallType"));
        }
    }

    [Test]
    public async Task Press_EnterAndBackspace_OpensValueAndReturns(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        window.Select("WallType");
        window.Press(PhysicalKey.Enter);
        await window.WaitForMembersAsync(cancellationToken);
        var openedType = window.OpenedObject!.Type;
        window.Press(PhysicalKey.Backspace);

        // Assert
        await Assert.That(openedType).IsEqualTo("Autodesk.Revit.DB.WallType");
        await Assert.That(window.OpenedObject!.Type).IsEqualTo("Autodesk.Revit.DB.Wall");
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Open_NewWindow_ShowsValueInOtherWindow(bool isClick, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        if (isClick)
        {
            window.Click(window.FindListRow("WallType").FindVisible<Button>().First(button => button.Command == window.GetMember("WallType").OpenCommand), RawInputModifiers.Control);
        }
        else
        {
            window.Select("WallType");
            window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        }

        await window.WaitAsync(() => desktop.Windows.Count == 2, cancellationToken);
        await desktop.Windows[1].WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Inspector.Path).HasSingleItem();
            await Assert.That(desktop.Windows[1].OpenedObject!.Type).IsEqualTo("Autodesk.Revit.DB.WallType");
            await Assert.That(desktop.Windows[1].Inspector.Path).Count().IsEqualTo(2);
        }
    }

    [Test]
    public async Task TogglePin_Member_ShowsItFirstForEachObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        window.GetMember("UniqueId").TogglePinCommand.Execute(null);
        ConnectedDesktop.Settle();
        var firstRows = window.Inspector.CurrentStep!.Rows.Take(2).Select(row => row.Name).ToArray();

        await desktop.Addin.OpenWindowAsync([GetDocument(desktop).ActiveView.Object]);
        await window.WaitAsync(() => window.OpenedObject?.Element?.ElementId == GetDocument(desktop).ActiveView.Id, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(firstRows).IsEquivalentTo(["Pinned", "UniqueId"], CollectionOrdering.Matching);
            await Assert.That(window.Inspector.CurrentStep!.Rows.Take(2).Select(row => row.Name)).IsEquivalentTo(["Pinned", "UniqueId"], CollectionOrdering.Matching);
            await Assert.That(window.Members.Count(member => member.Name == "UniqueId")).IsEqualTo(1);
            await Assert.That(await File.ReadAllTextAsync(Path.Combine(desktop.Folders.RoamingPath, "2027", "Settings", "PinnedMembers.json"), cancellationToken)).Contains("UniqueId");
        }
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    public async Task TogglePin_ParameterWithRepeatedName_PinsOnlyIt(int position, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        await window.OpenParametersAsync(cancellationToken);
        var path = GetFireCompartments(window)[position].Path;

        // Act
        GetFireCompartments(window)[position].TogglePinCommand.Execute(null);
        ConnectedDesktop.Settle();
        await desktop.Addin.OpenWindowAsync([GetWalls(desktop)[1].Object]);
        await window.WaitAsync(() => window.OpenedObject?.Element?.ElementId == GetWalls(desktop)[1].Id, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Members.Where(static member => member.IsPinned).Select(static member => member.Path)).IsEquivalentTo([path]);
            await Assert.That(((MemberRow)window.Inspector.CurrentStep!.Rows[1]).Path).IsEqualTo(path);
            await Assert.That(GetFireCompartments(window)).HasSingleItem();
        }
    }

    [Test]
    public async Task TogglePin_ParameterFromFileWithNames_RemovesItsPin(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => WritePinnedParameters(desktop, "Comments", "Mark"));
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        await window.OpenParametersAsync(cancellationToken);
        var pinnedBefore = window.Members.Where(static member => member.IsPinned).Select(static member => member.Name).ToArray();

        // Act
        window.GetMember("Mark").TogglePinCommand.Execute(null);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(pinnedBefore).IsEquivalentTo(["Comments", "Mark"], CollectionOrdering.Matching);
        await Assert.That(window.Members.Where(static member => member.IsPinned).Select(static member => member.Name)).IsEquivalentTo(["Comments"]);
    }

    [Test]
    public async Task PinnedMembers_NameAndPathOfParameter_ShowItOnce(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => WritePinnedParameters(desktop, "Mark", """Parameters["ALL_MODEL_MARK"]"""));
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        await window.OpenParametersAsync(cancellationToken);

        // Assert
        await Assert.That(window.Members.Count(static member => member.Name == "Mark")).IsEqualTo(1);
        await Assert.That(window.GetMember("Mark").IsPinned).IsTrue();
    }

    [Test]
    public async Task Click_PinButtonOfSelectedRow_PinsMember(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var buttonsBefore = window.FindListRow("Flipped").FindVisible<Button>().Count();

        // Act
        window.Select("Flipped");
        var pin = window.FindListRow("Flipped").FindVisible<Button>().Single();
        var tip = ToolTip.GetTip(pin);
        window.Click(pin);
        window.Select("Flipped");

        // Assert
        await Assert.That(buttonsBefore).IsEqualTo(0);
        await Assert.That(tip).IsEqualTo("Pin to Top");
        await Assert.That(ToolTip.GetTip(window.FindListRow("Flipped").FindVisible<Button>().Single())).IsEqualTo("Unpin");
        await Assert.That(window.Inspector.CurrentStep!.Rows.Take(2).Select(row => row.Name)).IsEquivalentTo(["Pinned", "Flipped"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Press_EnterOnGroup_HidesItsMembersAndSelectsGroup(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Select("Element");

        // Act
        window.Press(PhysicalKey.Enter);
        var namesOfCollapsed = window.Inspector.CurrentStep!.Rows.Take(2).Select(row => row.Name).ToArray();
        var selectedName = window.Inspector.CurrentStep!.SelectedRow?.Name;
        window.Press(PhysicalKey.Enter);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(namesOfCollapsed).IsEquivalentTo(["Element", "HostObject"], CollectionOrdering.Matching);
            await Assert.That(selectedName).IsEqualTo("Element");
            await Assert.That(window.Inspector.CurrentStep!.Rows[1].Name).IsEqualTo("AssemblyInstanceId");
        }
    }

    [Test]
    [Arguments(900)]
    [Arguments(1200)]
    [Arguments(1800)]
    public async Task Resize_Window_ShowsCompleteTypeOfException(int width, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetRoundDuct(desktop));

        // Act
        window.Resize(width, height: 800);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(IsCut(window.FindListRow("Width").FindVisible<TextBlock>().Single(text => text.Text == "InvalidOperationException"))).IsFalse();
    }

    [Test]
    public async Task Resize_WideWindow_ShowsCompleteNames(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);

        window.Inspector.Options.IsReversed = true;

        // Act
        window.Resize(width: 1800, height: 800);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        var names = window.VisibleRows.OfType<MemberRow>().Select(member => member.Name).ToHashSet();
        var cutNames = window.RowList.FindVisible<TextBlock>().Where(text => names.Contains(text.Text ?? string.Empty) && IsCut(text)).Select(text => text.Text);

        await Assert.That(names).Contains("GetValidWrappingLocationIndices()");
        await Assert.That(cutNames).IsEmpty();
    }

    [Test]
    public async Task Search_KindOfMembers_FindsNamesAndValuesOfKind(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var options = window.Inspector.Options;

        // Act
        options.SelectedKind = options.Kinds.First(kind => kind.Kind is MemberKind.Property);
        window.FindVisible<TextBox>().Single().Text = "partition";
        ConnectedDesktop.Settle();
        var foundByValue = window.Members.Select(member => member.Name).ToArray();

        window.FindVisible<TextBox>().Single().Text = "stacked";
        ConnectedDesktop.Settle();
        var foundByName = window.Members.Select(member => member.Name).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(foundByValue).IsEquivalentTo(["Name", "WallType"], CollectionOrdering.Matching);
            await Assert.That(foundByName).IsEquivalentTo(["IsStackedWall", "IsStackedWallMember", "StackedWallOwnerId"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Search_NoMemberFound_ShowsAllAfterClick(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var memberCount = window.Members.Count;

        // Act
        window.Inspector.CurrentStep!.SearchText = "Nothing has this name";
        ConnectedDesktop.Settle();
        var emptyState = window.FindVisible<EmptyState>().Single();
        window.Click(emptyState.FindVisible<Button>().Single());

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(emptyState.Header).IsEqualTo("No members found");
            await Assert.That(window.Members).Count().IsEqualTo(memberCount);
            await Assert.That(window.Inspector.CurrentStep!.SearchText).IsEmpty();
        }
    }

    [Test]
    public async Task Press_Letter_StartsSearch(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Select("Flipped");

        // Act
        window.KeyTextInput("w");
        ConnectedDesktop.Settle();
        window.KeyTextInput("i");
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.Inspector.CurrentStep!.SearchText).IsEqualTo("wi");
        await Assert.That(window.FindVisible<TextBox>().Single().IsFocused).IsTrue();
    }

    [Test]
    public async Task Press_AltF8OnDeferredMember_EvaluatesItInTransaction(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var stateBefore = window.GetMember("Flip()").Member.State;

        // Act
        window.Select("Flip()");
        window.Press(PhysicalKey.F8, RawInputModifiers.Alt);
        await window.WaitAsync(() => window.GetMember("Flip()") is { CanEvaluate: false, IsPending: false } && window.Inspector.CurrentStep!.IsOutdated, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(stateBefore).IsEqualTo(MemberState.Deferred);
            await Assert.That(window.FindListRow("Flip()").FindVisible<TextBlock>().Select(text => text.Text)).Contains("no return value");
        }
    }

    [Test]
    public async Task Refresh_DeletedElement_ShowsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var document = GetDocument(desktop);
        var wall = document.Walls[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        ModelCommands.Delete(desktop.Addin.Revit, [wall]);
        window.Press(PhysicalKey.F5);
        await window.WaitAsync(() => window.Inspector.CurrentStep!.Failure is not null, cancellationToken);

        // Assert
        await Assert.That(window.FindVisible<EmptyState>().Single().Header).IsEqualTo("The object is deleted");
        await Assert.That(window.FindVisible<RowListView>()).IsEmpty();
    }

    [Test]
    public async Task Refresh_ClosedDocument_ShowsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!);
        window.Press(PhysicalKey.F5);
        await window.WaitAsync(() => window.Inspector.CurrentStep!.Failure is not null, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.CurrentStep!.Failure!.Title).IsEqualTo("The document is closed");
        await Assert.That(window.Inspector.CurrentStep!.Status).IsEmpty();
    }

    [Test]
    public async Task Open_DialogBlocksRevitLongerThanTimeLimit_ShowsValuesAfterDialog(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        desktop.AfterNextObjects(() => desktop.Addin.Revit.IsDialogOpen = true);

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await desktop.ReportWaitAsync(cancellationToken);
        await window.WaitAsync(() => window.Members.Count > 0 && window.Inspector.IsWaiting, cancellationToken);
        timeProvider.Advance(TimeSpan.FromSeconds(30));
        ConnectedDesktop.Settle();
        var infoBar = window.FindVisible<InspectorView>().Single().FindVisible<InfoBar>().Single();
        var unreadCount = window.Members.Count(member => member.IsUnread);

        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(infoBar.Title).IsEqualTo("Waiting for Revit");
            await Assert.That(unreadCount).IsGreaterThan(0);
            await Assert.That(window.Inspector.IsWaiting).IsFalse();
            await Assert.That(window.FindVisible<InfoBar>()).IsEmpty();
        }
    }

    [Test]
    public async Task Press_Escape_StopsReading(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new DelayTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        SlowDown(desktop, "GetHostWallId");
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitAsync(() => timeProvider.HasStarted(SlowMemberDuration), cancellationToken);

        // Act
        window.Press(PhysicalKey.Escape);
        timeProvider.Advance(SlowMemberDuration);
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.GetMember("CrossSection").Text).IsEqualTo("Vertical");
            await Assert.That(window.GetMember("GetHostWallId()").CanEvaluate).IsTrue();
            await Assert.That(window.Members).All(member => !member.IsPending);
        }
    }

    [Test]
    public async Task Open_RequestWithoutObjects_OpensSelectionOfRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = GetWalls(desktop)[0];
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var header = window.FindVisible<EmptyState>().Single().Header;

        // Act
        desktop.Addin.Selection.Select([wall]);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(header).IsEqualTo("Select an object");
        await Assert.That(window.OpenedObject!.Element!.ElementId).IsEqualTo(wall.Id);
    }

    [Test]
    public async Task Open_OtherObject_ReleasesObjectsOfPreviousOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var openObjects = desktop.GetService<OpenObjects>();
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var countOfWall = CountValues();

        // Act
        for (var index = 1; index <= 3; index++)
        {
            var wall = GetWalls(desktop)[index];
            await desktop.Addin.OpenWindowAsync([wall.Object]);
            await window.WaitAsync(() => window.OpenedObject?.Element?.ElementId == wall.Id, cancellationToken);
            await window.WaitForMembersAsync(cancellationToken);
        }

        // Assert
        await Assert.That(countOfWall).IsGreaterThan(1);
        await Assert.That(CountValues()).IsBetween(countOfWall - 5, countOfWall + 5).Because("the walls have almost the same number of values with an identifier");

        // The tree has the page of each wall
        int CountValues() => openObjects.Count - window.Explorer.Tree.LoadedRows.Count(row => row.Content!.ObjectId is not null);
    }

    [Test]
    public async Task Open_ObjectWithEnumerator_ShowsItemsAfterMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = GetWalls(desktop);

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, CreateObjectWithItems(walls.Take(3)));
        await window.WaitForMembersAsync(cancellationToken);
        await window.WaitAsync(() => window.VisibleRows.OfType<ItemRow>().Count(item => !item.IsUnread) == 3, cancellationToken);

        // Assert
        var rows = window.Inspector.CurrentStep!.Rows;

        using (Assert.Multiple())
        {
            await Assert.That(rows[0].Name).IsEqualTo("APIObject");
            await Assert.That(rows[^5]).IsTypeOf<MemberRow>();
            await Assert.That(rows.TakeLast(4).Select(row => row.Name)).IsEquivalentTo(["Items", "[0]", "[1]", "[2]"], CollectionOrdering.Matching);
            await Assert.That(((GroupRow)rows[^4]).Count).IsEqualTo(3);
        }
    }

    [Test]
    public async Task Search_CollectionWithExplicitEnumerator_ShowsItems(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        await window.SearchAsync("Commands", cancellationToken);
        await window.WaitAsync(() => window.VisibleRows.OfType<ItemRow>().Any(static item => !item.IsUnread), cancellationToken);

        // Assert
        await Assert.That(window.Inspector.CurrentStep!.Rows[0].Name).IsEqualTo("Items");
    }

    [Test]
    public async Task Open_ItemOfObject_AddsItToPath(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = GetWalls(desktop);
        var window = await desktop.RequestWindowAsync(cancellationToken, CreateObjectWithItems(walls.Take(3)));
        await window.WaitAsync(() => window.VisibleRows.OfType<ItemRow>().Count(item => !item.IsUnread) == 3, cancellationToken);

        // Act
        window.VisibleRows.OfType<ItemRow>().ElementAt(1).OpenCommand.Execute(null);
        await window.WaitAsync(() => window.OpenedObject?.Element is not null, cancellationToken);

        // Assert
        await Assert.That(window.OpenedObject!.Element!.ElementId).IsEqualTo(walls[1].Id);
        await Assert.That(window.Inspector.Path).Count().IsEqualTo(2);
    }

    [Test]
    public async Task SearchText_ObjectWithEnumerator_FindsItemsAndMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var room = GetDocument(desktop).GetElements("Rooms")[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, CreateObjectWithItems([.. GetWalls(desktop).Take(200), room]));
        await window.WaitForMembersAsync(cancellationToken);
        var step = window.Inspector.CurrentStep!;

        // Act
        step.SearchText = "Material";
        ConnectedDesktop.Settle();
        var namesOfMembers = step.Rows.Select(row => row.Name).ToArray();
        step.SearchText = room.Name;
        await window.WaitAsync(() => step is { CanCancel: false, Rows.Count: > 0 }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(namesOfMembers).Contains("MaterialElement").And.DoesNotContain("Items");
            await Assert.That(step.Rows.Take(2).Select(row => row.Name)).IsEquivalentTo(["Items", "[200]"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Toggle_GroupOfItems_HidesItems(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, CreateObjectWithItems(GetWalls(desktop).Take(3)));
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        window.Inspector.CurrentStep!.Rows.OfType<GroupRow>().Last().ToggleCommand.Execute(null);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.VisibleRows.OfType<ItemRow>()).IsEmpty();
        await Assert.That(window.VisibleRows[^1].Name).IsEqualTo("Items");
    }

    [Test]
    public async Task SelectedKind_ObjectWithEnumerator_HidesItems(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, CreateObjectWithItems(GetWalls(desktop).Take(3)));
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        window.Inspector.Options.SelectedKind = window.Inspector.Options.Kinds.Single(kind => kind.Kind is MemberKind.Method);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.VisibleRows.OfType<ItemRow>()).IsEmpty();
    }

    [Test]
    [Arguments(null)]
    [Arguments(MemberKind.Property)]
    [Arguments(MemberKind.Method)]
    [Arguments(MemberKind.Extension)]
    public async Task SelectedKind_EachKind_ShowsIcons(MemberKind? kind, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        window.Inspector.Options.SelectedKind = window.Inspector.Options.Kinds.Single(filter => filter.Kind == kind);
        ConnectedDesktop.Settle();

        // Assert
        var rows = window.RowList.FindVisible<ListBoxItem>().Where(item => item.Content is MemberRow).ToArray();

        await Assert.That(rows).IsNotEmpty();
        await Assert.That(rows).All(row => row.FindVisible<SymbolIcon>().Any(icon => ToolTip.GetTip(icon) is string)).Because("the tooltip of the icon names the kind");
    }

    [Test]
    public async Task Refresh_SelectedItemOfObject_PreservesSelection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = GetWalls(desktop);
        var window = await desktop.RequestWindowAsync(cancellationToken, CreateObjectWithItems(walls.Take(3)));
        await window.WaitAsync(() => window.VisibleRows.OfType<ItemRow>().Count(item => !item.IsUnread) == 3, cancellationToken);
        var step = window.Inspector.CurrentStep!;
        var selectedRow = window.VisibleRows.OfType<ItemRow>().ElementAt(1);
        step.SelectedRow = selectedRow;

        // Act
        window.Press(PhysicalKey.F5);
        await window.WaitAsync(() => step.SelectedRow != selectedRow, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(step.SelectedRow).IsEqualTo(step.Rows[^2]).And.IsNotNull();
        await Assert.That(((ItemRow)step.SelectedRow!).ObjectName).IsEqualTo(walls[1].Name);
    }

    [Test]
    public async Task Refresh_SelectedObjectOfSet_PreservesSelection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = GetWalls(desktop);
        var window = await desktop.RequestWindowAsync(cancellationToken, walls[0], walls[1]);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);
        var step = window.Comparison;
        var comparison = step.Comparison;
        step.SelectedRow = step.Rows[1];

        // Act
        window.Press(PhysicalKey.F5);
        await window.WaitAsync(() => step.Comparison != comparison, cancellationToken);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);

        // Assert
        await Assert.That(step.SelectedRow).IsEqualTo(step.Rows[1]).And.IsNotNull();
        await Assert.That(window.ObjectTable.SelectedItem).IsEqualTo(step.Rows[1]);
    }

    [Test]
    public async Task Open_ObjectWithRejectedItems_ShowsMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, new ItemSource(static () => throw new Autodesk.Revit.Exceptions.InvalidOperationException("The object has no items.")));
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(window.Inspector.CurrentStep!.Failure).IsNull();
        await Assert.That(window.VisibleRows[0].Name).IsEqualTo("APIObject");
    }

    [Test]
    [Arguments("Color", "Materials", "Autodesk.Revit.DB.Color")]
    [Arguments("Orientation", "Walls", "Autodesk.Revit.DB.XYZ")]
    public async Task Open_ValueWithMembers_ShowsThem(string memberName, string category, string type, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetDocument(desktop).GetElements(category)[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        window.GetMember(memberName).OpenCommand.Execute(null);
        await window.WaitAsync(() => window.OpenedObject?.Type == type, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(window.Inspector.Path.Select(step => step.Target.Name).Last()).IsEqualTo(memberName);
        await Assert.That(window.Members).IsNotEmpty();
    }

    private static bool IsCut(TextBlock text)
    {
        return text.TextLayout.TextLines.Any(line => line.HasCollapsed);
    }

    private static SampleDocument GetDocument(ConnectedDesktop desktop)
    {
        return desktop.Addin.Revit.Session.ActiveDocument!;
    }

    private static IReadOnlyList<SampleElement> GetWalls(ConnectedDesktop desktop)
    {
        return GetDocument(desktop).Walls;
    }

    private static void SlowDown(ConnectedDesktop desktop, string memberName)
    {
        desktop.Addin.Revit.Session.MemberDelay = new SlowMembers(SlowMemberDuration, memberName);
    }

    private static ItemSource CreateObjectWithItems(IEnumerable<object> items)
    {
        return new ItemSource(() => items);
    }

    private static IEnumerable<string> CreateTexts(int count)
    {
        return Enumerable.Range(1, count).Select(static number => $"Element {number}");
    }

    private static SampleElement GetRoundDuct(ConnectedDesktop desktop)
    {
        return GetDocument(desktop).GetElements("Ducts").First(static duct => duct is SampleDuct { IsRound: true });
    }

    private static MemberRow[] GetFireCompartments(MainWindow window)
    {
        return window.Members.Where(static member => member.Name == "Fire Compartment").OrderBy(static member => member.Path, StringComparer.Ordinal).ToArray();
    }

    private static void WritePinnedParameters(ConnectedDesktop desktop, params string[] titles)
    {
        var members = titles.Select(static title => new JsonObject { ["kind"] = "parameter", ["declaringType"] = "Autodesk.Revit.DB.Wall", ["title"] = title });
        var folder = Directory.CreateDirectory(Path.Combine(desktop.Folders.RoamingPath, "2027", "Settings"));
        File.WriteAllText(Path.Combine(folder.FullName, "PinnedMembers.json"), new JsonObject { ["members"] = new JsonArray([.. members]) }.ToJsonString());
    }
}
