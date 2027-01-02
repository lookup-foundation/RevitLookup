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
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Rows;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Tests.BottomPanel.Events;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Elements;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ObjectReplacementTests
{
    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    public async Task IsFindingRows_OpenObject_ReadsHiddenMembersAfterTree(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var objectReader = desktop.GetService<ObjectReader>();
        var previousWall = await objectReader.OpenAsync($"{desktop.Walls[2].Id}", documentId: null, cancellationToken);
        var nextWall = await objectReader.OpenAsync($"{desktop.Walls[1].Id}", documentId: null, cancellationToken);
        await desktop.ChangeDelayAsync(ContentDelays.Replacement, cancellationToken);
        window.Inspector.Open([previousWall.ObjectId]);
        await desktop.WaitForNextObjectAsync(window, _timeProvider, cancellationToken);
        window.Inspector.IsFindingRows = true;

        // Act
        window.Inspector.Open([nextWall.ObjectId]);
        Advance(responseCount: 10);
        var hasUnreadVisibleRow = window.VisibleRows.Any(row => row.IsUnread);
        var hasUnreadHiddenMember = window.Members.Any(member => member.IsUnread);
        window.Inspector.IsFindingRows = false;
        Advance(responseCount: 10);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(hasUnreadVisibleRow).IsFalse();
            await Assert.That(hasUnreadHiddenMember).IsTrue().Because("the requests of the tree precede the hidden members");
            await Assert.That(window.Members.Any(member => member.IsUnread)).IsFalse();
        }

        void Advance(int responseCount)
        {
            for (var index = 0; index < responseCount; index++)
            {
                _timeProvider.Advance(desktop.Addin.Revit.Settings.Delay);
                ConnectedDesktop.RunJobs();
            }
        }
    }

    [Test]
    public async Task Open_ValueOrParametersAndReturn_ShowsNoEmptyContent(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await OpenWallAsync(desktop, cancellationToken);
        using var recorder = new ContentRecorder(window.Inspector, window.OpenProfiler());
        var hasItems = false;
        window.Inspector.PropertyChanged += (_, _) => hasItems |= window.Inspector.CurrentStep is ItemsStep;

        // Act
        window.GetMember("WallType").OpenCommand.Execute(null);
        await window.WaitForMembersAsync(cancellationToken);
        window.Inspector.GoBackCommand.Execute(null);
        await window.WaitForMembersAsync(cancellationToken);
        await window.OpenParametersAsync(cancellationToken);
        window.Inspector.GoBackCommand.Execute(null);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recorder.Contents.Where(content => !content.IsComplete)).IsEmpty();
            await Assert.That(recorder.Contents.Select(content => content.Step).Distinct()).IsEquivalentTo(["WallType", $"Wall {desktop.Walls[0].Id}", "Parameters (28)"]);
            await Assert.That(hasItems).IsFalse().Because("the window knows the parameters before the previous list closes");
        }
    }

    [Test]
    public async Task Follow_NextSelectionOfSeveralObjects_ShowsNoEmptyList(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0], desktop.Walls[1]);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);
        var names = new List<string?>();
        window.Inspector.PropertyChanged += (_, _) => names.AddRange(window.Inspector.CurrentStep!.Rows.Select(row => row.Name).DefaultIfEmpty());

        // Act
        desktop.Addin.Selection.Select([.. desktop.Walls.Skip(2).Take(3)]);
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);

        // Assert
        await Assert.That(names).IsNotEmpty().And.DoesNotContain((string?)null).And.DoesNotContain(string.Empty);
    }

    [Test]
    public async Task Open_UnknownClass_ShowsBarsAfterDelay(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var typeId = ((ObjectValue)window.GetMember("WallType").Member.Value!).ObjectId;
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Inspector.Open([typeId]);
        _timeProvider.Advance(ContentDelays.Replacement - TimeSpan.FromMilliseconds(1));
        ConnectedDesktop.RunJobs();
        var stepBeforeDelay = window.Inspector.CurrentStep!;
        var rowCountBeforeDelay = window.VisibleRows.Count;
        var barsBeforeDelay = window.FindVisible<RowListView>().Single().FindVisible<Skeleton>().ToArray();
        _timeProvider.Advance(TimeSpan.FromMilliseconds(1));
        await window.WaitAsync(() => window.Inspector.CurrentStep != stepBeforeDelay, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(stepBeforeDelay.Target.Name).IsEqualTo($"Wall {desktop.Walls[0].Id}");
            await Assert.That(rowCountBeforeDelay).IsGreaterThan(0);
            await Assert.That(barsBeforeDelay).IsEmpty();
            await Assert.That(window.FindVisible<RowListView>().Single().FindVisible<Skeleton>()).IsNotEmpty().And.All(static bar => bar.FindResource("SkeletonDelay") is TimeSpan { Ticks: 0 }).Because("the bars don't wait a second time");
        }
    }

    [Test]
    public async Task Open_OtherObjectDuringReplacement_StartsNextDelay(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var wall = window.Inspector.CurrentStep;
        desktop.Addin.Revit.IsDialogOpen = true;
        window.Inspector.Open([((ObjectValue)window.GetMember("WallType").Member.Value!).ObjectId]);
        _timeProvider.Advance(ContentDelays.Replacement / 2);
        ConnectedDesktop.RunJobs();

        // Act
        window.Inspector.Open([((ObjectValue)window.GetMember("Location").Member.Value!).ObjectId]);
        _timeProvider.Advance(ContentDelays.Replacement - TimeSpan.FromMilliseconds(1));
        ConnectedDesktop.RunJobs();
        var stepBeforeDelay = window.Inspector.CurrentStep;
        _timeProvider.Advance(TimeSpan.FromMilliseconds(1));
        await window.WaitAsync(() => !window.IsReplacing, cancellationToken);

        // Assert
        await Assert.That(stepBeforeDelay).IsEqualTo(wall);
    }

    [Test]
    public async Task Open_KnownClass_ShowsNamesAfterDelay(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var names = window.Members.Select(member => member.Name).ToArray();
        var wallStatus = window.Inspector.CurrentStep!.Status;
        await desktop.ChangeDelayAsync(TimeSpan.FromSeconds(1), cancellationToken);

        // Act
        desktop.Select(desktop.Walls[1]);
        await window.WaitAsync(() => window.IsReplacing, cancellationToken);
        var statusBeforeDelay = window.Inspector.CurrentStep!.Status;
        _timeProvider.Advance(ContentDelays.Replacement);
        await window.WaitAsync(() => !window.IsReplacing, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(statusBeforeDelay).IsEqualTo(wallStatus);
            await Assert.That(window.Members.Select(member => member.Name)).IsEquivalentTo(names);
            await Assert.That(window.Members).All(member => member.Member.ComputationMilliseconds is null);
            await Assert.That(window.Inspector.Details.Content).IsNull();
            await Assert.That(window.FindVisible<RowListView>().Single().FindVisible<Skeleton>()).IsNotEmpty();
        }
    }

    [Test]
    public async Task GoBack_LoadedStep_ShowsItAtOnce(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var step = window.Inspector.CurrentStep!;
        window.GetMember("WallType").OpenCommand.Execute(null);
        await window.WaitForMembersAsync(cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Inspector.GoBackCommand.Execute(null);

        // Assert
        await Assert.That(window.Inspector.CurrentStep).IsEqualTo(step);
        await Assert.That(window.Members).All(member => !member.IsUnread);
    }

    [Test]
    public async Task GoBack_ValueWithoutResponse_ReturnsToVisibleObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var step = window.Inspector.CurrentStep!;
        desktop.Addin.Revit.IsDialogOpen = true;
        window.GetMember("WallType").OpenCommand.Execute(null);
        await window.WaitAsync(() => window.IsReplacing, cancellationToken);

        // Act
        window.Inspector.GoBackCommand.Execute(null);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.IsReplacing).IsFalse();
            await Assert.That(window.Inspector.CurrentStep).IsEqualTo(step);
            await Assert.That(step.State).IsEqualTo(StepState.Open);
        }
    }

    [Test]
    public async Task Press_ReplacedObject_IgnoresCommands(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await OpenWallAsync(desktop, cancellationToken);
        window.Select("WallType");
        desktop.Addin.Revit.IsDialogOpen = true;
        window.Inspector.Open([((ObjectValue)window.GetMember("WallType").Member.Value!).ObjectId]);
        ConnectedDesktop.RunJobs();
        var requestedPath = window.Inspector.RequestedPath;
        var evaluationCount = desktop.Requests!.Count("inspection/evaluate");

        // Act
        window.Click(window.RowList.FindVisible<ListBoxItem>().First(item => item.Content is MemberRow { Name: not "WallType" }));
        window.Press(PhysicalKey.Enter);
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        window.GetMember("WallType").OpenCommand.Execute(null);
        window.Members.First(member => member.CanEvaluate).EvaluateCommand.Execute(null);
        var copiedText = await window.Inspector.CreateCopyTextAsync(CopyFormat.Value);
        window.Press(PhysicalKey.ArrowDown);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Inspector.CurrentStep!.SelectedRow!.Name).IsEqualTo("WallType");
            await Assert.That(window.Inspector.RequestedPath).IsEqualTo(requestedPath);
            await Assert.That(desktop.Requests.Count("inspection/evaluate")).IsEqualTo(evaluationCount);
            await Assert.That(desktop.Windows).HasSingleItem();
            await Assert.That(copiedText).IsNull();
        }
    }

    [Test]
    public async Task Press_KeyOfWindowDuringReplacement_OpensSearch(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await OpenWallAsync(desktop, cancellationToken);
        window.Select("WallType");
        desktop.OnNextObjectsOpened(() => desktop.Addin.Revit.IsDialogOpen = true);
        desktop.Addin.Selection.Select([desktop.Walls[1]]);
        await window.WaitAsync(() => window.IsReplacing, cancellationToken);

        // Act
        window.Press(PhysicalKey.K, RawInputModifiers.Control);

        // Assert
        await Assert.That(window.Explorer.IsSearchOpen).IsTrue();
    }

    [Test]
    public async Task Type_SearchDuringReplacement_FiltersNextObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await OpenWallAsync(desktop, cancellationToken);
        desktop.OnNextObjectsOpened(() => desktop.Addin.Revit.IsDialogOpen = true);
        desktop.Addin.Selection.Select([desktop.Walls[1]]);
        await window.WaitAsync(() => window.IsReplacing, cancellationToken);

        // Act
        window.Inspector.CurrentStep!.SearchText = "Flipped";
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitAsync(() => !window.IsReplacing, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.CurrentStep!.SearchText).IsEqualTo("Flipped");
        await Assert.That(window.Members.Select(member => member.Name)).Contains("Flipped").And.DoesNotContain("WallType");
    }

    [Test]
    public async Task Type_SearchDuringRequestOfParameters_FiltersParameters(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        DirectRequests.Current!.Duration = TimeSpan.FromMilliseconds(20);
        window.GetMember("GetOrderedParameters()").OpenCommand.Execute(null);
        ConnectedDesktop.RunJobs();

        // Act
        window.Inspector.CurrentStep!.SearchText = "Height";
        await window.WaitAsync(() =>
        {
            _timeProvider.Advance(TimeSpan.FromMilliseconds(5));

            return window.Inspector.CurrentStep is MembersStep { HasKinds: false };
        }, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.CurrentStep!.SearchText).IsEqualTo("Height");
        await Assert.That(window.Members.Select(member => member.Name)).IsNotEmpty().And.All(static name => name.Contains("Height"));
    }

    [Test]
    public async Task Open_ParametersWithoutValues_ShowsThemAfterOneDelay(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        DirectRequests.Current!.Duration = TimeSpan.FromMilliseconds(100);
        var start = _timeProvider.GetTimestamp();

        // Act
        window.GetMember("GetOrderedParameters()").OpenCommand.Execute(null);
        await window.WaitAsync(() =>
        {
            _timeProvider.Advance(TimeSpan.FromMilliseconds(5));

            return !window.IsReplacing;
        }, cancellationToken);

        // Assert
        await Assert.That(_timeProvider.GetElapsedTime(start)).IsLessThan(ContentDelays.Replacement + TimeSpan.FromMilliseconds(20));
    }

    [Test]
    public async Task Layout_ChangedDuringRequestOfDetails_ShowsNextObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0], desktop.Walls[1]);
        window.Resize(width: 1400, height: 860);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);
        var inspection = (DirectInspection)desktop.GetService<IInspection>();
        var requests = DirectRequests.Current!;
        requests.Duration = TimeSpan.FromMilliseconds(1);
        desktop.Addin.Selection.Select([desktop.Walls[2]]);
        await window.WaitAsync(() =>
        {
            _timeProvider.Advance(requests.Duration);

            return inspection.PreviewRequestCount > 0;
        }, cancellationToken);

        // Act
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;

        for (var elapsed = TimeSpan.Zero; elapsed < ContentDelays.Replacement; elapsed += requests.Duration)
        {
            _timeProvider.Advance(requests.Duration);
            ConnectedDesktop.RunJobs();
        }

        var nextStep = window.Inspector.CurrentStep;
        requests.Duration = TimeSpan.Zero;
        desktop.Addin.Selection.Select([.. desktop.Walls.Take(3)]);

        // Assert
        await Assert.That(nextStep).IsTypeOf<MembersStep>();
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);
    }

    [Test]
    public async Task Follow_SameSelection_PreservesPath(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await OpenWallAsync(desktop, cancellationToken);
        window.GetMember("Flip()").Find();
        var step = window.Inspector.CurrentStep;

        // Act
        desktop.Addin.Selection.Select([desktop.Walls[0]]);
        await window.WaitAsync(() => window.Explorer.SelectionTracker.OpenSelectionTask is { IsCompleted: true }, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.CurrentStep).IsEqualTo(step);
        await Assert.That(window.IsReplacing).IsFalse();
    }

    [Test]
    public async Task Open_NextObjectDuringPause_ShowsItAfterPause(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var previousStep = window.Inspector.CurrentStep;
        var nextWall = await desktop.GetService<ObjectReader>().OpenAsync($"{desktop.Walls[1].Id}", documentId: null, cancellationToken);

        // Act
        window.Inspector.Pause();
        window.Inspector.Open([nextWall.ObjectId]);
        await window.WaitAsync(() => window.Inspector.RequestedPath is [{ HasContent: true, CanCancel: false }], cancellationToken);
        var stepDuringPause = window.Inspector.CurrentStep;
        window.Inspector.Resume();
        await window.WaitAsync(() => !window.IsReplacing, cancellationToken);

        // Assert
        await Assert.That(stepDuringPause).IsSameReferenceAs(previousStep);
        await Assert.That(window.Inspector.ObjectIds).IsEquivalentTo([nextWall.ObjectId]);
    }

    [Test]
    public async Task Follow_NextObject_DoesNotWaitForValuesOfPreviousOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        DirectRequests.Current!.Duration = TimeSpan.FromSeconds(1);
        desktop.Addin.Selection.Select([desktop.Walls[1]]);
        await window.WaitAsync(() => window.IsReplacing, cancellationToken);
        _timeProvider.Advance(ContentDelays.Replacement);
        await window.WaitAsync(() => window is { IsReplacing: false, VisibleRows.Count: > 0 }, cancellationToken);
        var previousStep = window.Inspector.CurrentStep!;

        // Act
        desktop.Addin.Selection.Select([desktop.Walls[2]]);
        await window.WaitAsync(() => window.IsReplacing, cancellationToken);
        var stateDuringReplacement = previousStep.State;
        await window.WaitAsync(() =>
        {
            _timeProvider.Advance(TimeSpan.FromSeconds(1));

            return !window.IsReplacing && window.Members.Any(member => !member.IsUnread);
        }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(stateDuringReplacement).IsEqualTo(StepState.Replaced);
            await Assert.That(window.Inspector.CurrentStep).IsNotEqualTo(previousStep);
            await Assert.That(previousStep.Rows.OfType<MemberRow>()).All(member => member.Member.ComputationMilliseconds is null).Because("the selection cancels the requests that wait for a response");
        }
    }

    [Test]
    public async Task Open_ObjectWithSlowItems_ShowsMembersFirst(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var previousStep = window.Inspector.CurrentStep!;
        desktop.ChangeDelayOnNextObjectsOpened(TimeSpan.FromSeconds(1));

        // Act
        await desktop.Addin.OpenWindowAsync(new ItemSource(() => desktop.Walls));
        await window.WaitAsync(() =>
        {
            _timeProvider.Advance(TimeSpan.FromMilliseconds(100));

            return window.Inspector.CurrentStep is { Rows.Count: > 0 } step && step != previousStep;
        }, cancellationToken);

        var step = window.Inspector.CurrentStep!;
        var firstRows = step.Rows;
        await window.WaitAsync(() =>
        {
            _timeProvider.Advance(TimeSpan.FromMilliseconds(100));

            return GetItems(step).Length > 0;
        }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(firstRows.OfType<MemberRow>()).IsNotEmpty();
            await Assert.That(firstRows.OfType<ItemRow>()).IsEmpty();
            await Assert.That(step.Rows.Take(firstRows.Count).Select(row => row.Name)).IsEquivalentTo(firstRows.Select(row => row.Name), CollectionOrdering.Matching);
            await Assert.That(GetItems(step)).Count().IsEqualTo(desktop.Walls.Count);
        }
    }

    [Test]
    [Arguments(2)]
    [Arguments(5)]
    public async Task Refresh_CollectionWithOtherCount_ShowsNoEmptyRow(int nextCount, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var items = desktop.Walls.Take(3).ToList();
        var window = await OpenItemsAsync(desktop, items, cancellationToken);
        var step = window.Inspector.CurrentStep!;
        step.SelectedRow = GetItems(step)[1];
        var lists = new List<string> { string.Join(", ", items.Select(item => item.Name)) };

        // Act
        items.Clear();
        items.AddRange(desktop.Walls.Skip(1).Take(nextCount));
        window.Inspector.RefreshCommand.Execute(null);
        await window.WaitAsync(() =>
        {
            lists.Add(string.Join(", ", GetItems(step).Select(row => row.ObjectName)));

            return GetItems(step).Length == nextCount && !step.IsLoading;
        }, cancellationToken);

        // Assert
        await Assert.That(lists.Distinct()).IsEquivalentTo([lists[0], string.Join(", ", items.Select(item => item.Name))], CollectionOrdering.Matching);
        await Assert.That(step.SelectedRow).IsEqualTo(GetItems(step)[0]).Because("the wall has another position in the collection");
    }

    [Test]
    public async Task Refresh_CollectionWithoutTexts_ShowsNextObjectsAfterDelay(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var inspection = (DirectInspection)desktop.GetService<IInspection>();
        var items = desktop.Walls.Take(3).ToList();
        var window = await OpenItemsAsync(desktop, items, cancellationToken);
        var step = window.Inspector.CurrentStep!;
        await desktop.ChangeDelayAsync(TimeSpan.FromSeconds(1), cancellationToken);

        // Act
        items.RemoveAt(0);
        window.Inspector.RefreshCommand.Execute(null);
        ConnectedDesktop.RunJobs();
        var requestCount = inspection.DescribedObjects.Count;
        await window.WaitAsync(() =>
        {
            var isDescribingItems = inspection.DescribedObjects.Count > requestCount;
            _timeProvider.Advance(isDescribingItems ? TimeSpan.Zero : TimeSpan.FromSeconds(1));

            return isDescribingItems;
        }, cancellationToken);

        _timeProvider.Advance(ContentDelays.Replacement - TimeSpan.FromMilliseconds(1));
        ConnectedDesktop.RunJobs();
        var itemCountBeforeDelay = GetItems(step).Length;
        _timeProvider.Advance(TimeSpan.FromMilliseconds(1));
        await window.WaitAsync(() => GetItems(step).Length == 2, cancellationToken);

        // Assert
        await Assert.That(itemCountBeforeDelay).IsEqualTo(3);
        await Assert.That(GetItems(step)).All(row => row.IsUnread);
    }

    [Test]
    public async Task OpenParameter_ListOfParameters_RemainsUntilParameterOpens(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await OpenWallAsync(desktop, cancellationToken);
        await window.OpenParametersAsync(cancellationToken);
        var step = window.Inspector.CurrentStep!;
        var parameterNames = step.Rows.Select(static row => row.Name).ToArray();
        var visibleNames = new List<string[]>();
        window.Inspector.PropertyChanged += (_, _) => visibleNames.Add(window.Inspector.CurrentStep!.Rows.Select(static row => row.Name).ToArray());

        // Act
        window.Members[0].OpenParameter(isNewWindow: false);
        await window.WaitAsync(() => window.Inspector.CurrentStep != step, cancellationToken);

        // Assert
        await Assert.That(visibleNames).All(names => names.SequenceEqual(parameterNames) || names.Contains("Definition"));
        await Assert.That(window.Inspector.Path).Count().IsEqualTo(3);
    }

    private async Task<LookupWindow> OpenWallAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Resize(width: 1400, height: 860);
        await window.WaitForMembersAsync(cancellationToken);
        _timeProvider.Advance(ContentDelays.Request);
        await window.WaitForDetailsAsync(cancellationToken);

        return window;
    }

    private static async Task<LookupWindow> OpenItemsAsync(ConnectedDesktop desktop, IReadOnlyList<SampleElement> items, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, new ItemSource(() => items));
        await window.WaitForMembersAsync(cancellationToken);
        await window.WaitAsync(() => window.VisibleRows.OfType<ItemRow>().Count(item => !item.IsUnread) == items.Count, cancellationToken);

        return window;
    }

    private static ItemRow[] GetItems(InspectorStep step)
    {
        return [..step.Rows.OfType<ItemRow>()];
    }
}
