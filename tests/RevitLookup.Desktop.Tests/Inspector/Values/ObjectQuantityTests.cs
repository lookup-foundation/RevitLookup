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
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Units;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Values;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ObjectQuantityTests
{
    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    [Arguments(QuantityUnitSystem.Project, QuantityUnitSystem.Metric)]
    [Arguments(QuantityUnitSystem.Metric, QuantityUnitSystem.Metric)]
    [Arguments(QuantityUnitSystem.Imperial, QuantityUnitSystem.Imperial)]
    public async Task Open_Faces_ShowsAreasInSelectedUnits(QuantityUnitSystem unitSystem, QuantityUnitSystem expectedUnits, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        SelectSettings(desktop, unitSystem);

        // Act
        var window = await OpenFacesAsync(desktop, cancellationToken);

        // Assert
        var areas = FormatAreas(desktop, expectedUnits);
        using (Assert.Multiple())
        {
            await Assert.That(areas.Distinct().Count()).IsGreaterThan(2);
            await Assert.That(ReadAreas(window)).IsEquivalentTo(areas, CollectionOrdering.Matching);
            await Assert.That(window.Inspector.CurrentStep!.Rows.Cast<ItemRow>().Select(static row => row.Value!.Text)).IsEquivalentTo(areas.Select(static area => $"PlanarFace, {area}"), CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments(0)]
    [Arguments(10)]
    [Arguments(100)]
    public async Task UnitSystem_ChangeForFaces_ReplacesAreasTogether(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenFacesAsync(desktop, cancellationToken);
        window.Inspector.CurrentStep!.SelectedRow = window.Inspector.CurrentStep!.Rows[1];
        await WaitAsync(desktop, window, cancellationToken);
        var metricAreas = FormatAreas(desktop, QuantityUnitSystem.Metric);
        var imperialAreas = FormatAreas(desktop, QuantityUnitSystem.Imperial);
        await desktop.ChangeDelayAsync(TimeSpan.FromMilliseconds(responseMilliseconds), cancellationToken);
        var recorder = new FrameRecorder<(string List, string Details)>(_timeProvider, () => (ReadList(window), window.DetailsValues.GetValueOrDefault("Value", string.Empty)));

        // Act
        recorder.Record(TimeSpan.FromSeconds(1), () => SelectSettings(desktop, QuantityUnitSystem.Imperial));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recorder.Frames.Select(static frame => frame.Content.List).Distinct()).Count().IsEqualTo(2);
            await Assert.That(recorder.Frames.Select(static frame => frame.Content.Details).Distinct()).IsEquivalentTo([$"PlanarFace, {metricAreas[1]}", $"PlanarFace, {imperialAreas[1]}"], CollectionOrdering.Matching);
            await Assert.That(recorder.Frames[^1].Content.List).Contains(imperialAreas[0]).And.DoesNotContain(" m²");
            await Assert.That(recorder.Frames[^1].Time).IsLessThanOrEqualTo(ContentDelays.Replacement);
        }
    }

    [Test]
    [Arguments(0)]
    [Arguments(100)]
    public async Task GoBack_UnitsChanged_NeverShowsPreviousAreas(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenFacesAsync(desktop, cancellationToken);
        ((ItemRow)window.Inspector.CurrentStep!.Rows[0]).OpenCommand.Execute(null);
        await WaitAsync(desktop, window, cancellationToken);
        SelectSettings(desktop, QuantityUnitSystem.Imperial);
        await WaitAsync(desktop, window, cancellationToken);
        await desktop.ChangeDelayAsync(TimeSpan.FromMilliseconds(responseMilliseconds), cancellationToken);
        var recorder = new FrameRecorder<string>(_timeProvider, () => window.Inspector.CurrentStep is ItemsStep ? ReadList(window) : string.Empty);

        // Act
        recorder.Record(TimeSpan.FromSeconds(1), () => window.Inspector.GoBackCommand.Execute(null));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recorder.Frames.Select(static frame => frame.Content)).ContainsOnly(static list => !list.Contains(" m²"));
            await Assert.That(recorder.Frames[^1].Content).Contains(" SF");
            await Assert.That(recorder.Frames[^1].Time).IsLessThanOrEqualTo(ContentDelays.Replacement);
        }
    }

    [Test]
    public async Task UnitSystem_ChangeForOpenFace_ChangesDetails(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenFacesAsync(desktop, cancellationToken);
        ((ItemRow)window.Inspector.CurrentStep!.Rows[0]).OpenCommand.Execute(null);
        await window.WaitForMembersAsync(cancellationToken);
        await window.WaitForDetailsAsync(cancellationToken);
        var areaBefore = window.DetailsValues["Value"];

        // Act
        SelectSettings(desktop, QuantityUnitSystem.Imperial);
        await window.WaitForMembersAsync(cancellationToken);
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        var metricAreas = FormatAreas(desktop, QuantityUnitSystem.Metric);
        var imperialAreas = FormatAreas(desktop, QuantityUnitSystem.Imperial);
        await Assert.That((areaBefore, window.DetailsValues["Value"])).IsEqualTo((metricAreas[0], imperialAreas[0]));
    }

    [Test]
    public async Task UnitSystem_ChangeForSolid_ChangesTextsOfItsFaces(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSolidAsync(desktop, cancellationToken);
        window.GetMember("Faces").Find();
        await window.WaitForDetailsAsync(cancellationToken);
        var itemsBefore = window.DetailsValues["Contains"];

        // Act
        SelectSettings(desktop, QuantityUnitSystem.Imperial);
        await window.WaitForMembersAsync(cancellationToken);
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        var metricAreas = FormatAreas(desktop, QuantityUnitSystem.Metric);
        var imperialAreas = FormatAreas(desktop, QuantityUnitSystem.Imperial);
        using (Assert.Multiple())
        {
            await Assert.That(itemsBefore).StartsWith($"PlanarFace, {metricAreas[0]}, PlanarFace, {metricAreas[1]}");
            await Assert.That(window.DetailsValues["Contains"]).StartsWith($"PlanarFace, {imperialAreas[0]}, PlanarFace, {imperialAreas[1]}");
        }
    }

    [Test]
    [Arguments(QuantityUnitSystem.Metric, QuantityUnitSystem.Imperial)]
    [Arguments(QuantityUnitSystem.Imperial, QuantityUnitSystem.Metric)]
    public async Task Search_VisibleArea_FindsOnlyItsFaces(QuantityUnitSystem unitSystem, QuantityUnitSystem otherUnitSystem, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        SelectSettings(desktop, unitSystem);
        var window = await OpenFacesAsync(desktop, cancellationToken);
        var area = ReadAreas(window)[0];
        var otherArea = FormatAreas(desktop, otherUnitSystem)[0];
        var expectedAreas = ReadAreas(window).Where(text => text.Contains(area, StringComparison.Ordinal)).ToArray();

        // Act
        var foundAreas = await SearchAsync(area);
        var foundOtherAreas = await SearchAsync(otherArea);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(foundAreas).IsEquivalentTo(expectedAreas, CollectionOrdering.Matching);
            await Assert.That(foundAreas.Count).IsLessThan(FormatAreas(desktop, unitSystem).Length);
            await Assert.That(foundOtherAreas).IsEmpty();
        }

        async Task<IReadOnlyList<string>> SearchAsync(string text)
        {
            var step = window.Inspector.CurrentStep!;
            step.SearchText = text;
            await window.WaitAsync(() => !step.CanCancel, cancellationToken);
            ConnectedDesktop.RunJobs();

            return ReadAreas(window);
        }
    }

    [Test]
    [Arguments(QuantityUnitSystem.Project, QuantityUnitSystem.Metric)]
    [Arguments(QuantityUnitSystem.Metric, QuantityUnitSystem.Metric)]
    [Arguments(QuantityUnitSystem.Imperial, QuantityUnitSystem.Imperial)]
    public async Task Copy_Faces_CopiesAllDigitsOfSelectedUnits(QuantityUnitSystem unitSystem, QuantityUnitSystem expectedUnits, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        SelectSettings(desktop, unitSystem, decimalDigitCount: 0);
        var window = await OpenFacesAsync(desktop, cancellationToken);
        window.RowList.SelectAll();
        ConnectedDesktop.RunJobs();

        // Act
        var text = await window.Inspector.CreateCopyTextAsync(CopyFormat.ObjectName);

        // Assert
        var areas = FormatAreas(desktop, expectedUnits);
        await Assert.That(text!.Split(Environment.NewLine)).IsEquivalentTo(areas.Select(static area => $"PlanarFace, {area}"), CollectionOrdering.Matching);
    }

    [Test]
    public async Task DecimalDigitCount_ChangeForFaces_RoundsAreasOfOpenAndPreviousList(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenFacesAsync(desktop, cancellationToken);
        var areas = FormatAreas(desktop, QuantityUnitSystem.Metric);
        var requestCount = desktop.Requests!.Count("inspection/describe");

        // Act
        SelectSettings(desktop, QuantityUnitSystem.Project, decimalDigitCount: 2);
        ConnectedDesktop.RunJobs();
        var openAreas = ReadAreas(window);
        var requestCountAfterChange = desktop.Requests.Count("inspection/describe");
        ((ItemRow)window.Inspector.CurrentStep!.Rows[0]).OpenCommand.Execute(null);
        await window.WaitForMembersAsync(cancellationToken);
        SelectSettings(desktop, QuantityUnitSystem.Project, decimalDigitCount: 1);
        window.Inspector.GoBackCommand.Execute(null);
        ConnectedDesktop.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(openAreas).IsEquivalentTo(areas.Select(static area => $"{new NumberFormat(2).Round(area[..^3])} m²"), CollectionOrdering.Matching);
            await Assert.That(requestCountAfterChange).IsEqualTo(requestCount);
            await Assert.That(ReadAreas(window)).IsEquivalentTo(areas.Select(static area => $"{new NumberFormat(1).Round(area[..^3])} m²"), CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments(null)]
    [Arguments(0)]
    public async Task Copy_ValueWithQuantity_CopiesAllDigits(int? decimalDigitCount, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        SelectSettings(desktop, QuantityUnitSystem.Imperial, decimalDigitCount);
        var window = await OpenAsync(desktop, $"{desktop.Walls[0].Id}.Location", cancellationToken);
        window.GetMember("Curve").Find();
        await window.WaitForDetailsAsync(cancellationToken);

        // Act
        var text = await window.Inspector.CreateCopyTextAsync(CopyFormat.Value);

        // Assert
        var length = ProjectUnits.Imperial.Convert(SampleQuantity.FromMillimeters(desktop.Walls[0].Geometry!.Axis!.Length * 1000)).Text;
        await Assert.That((text, window.GetMember("Curve").Text)).IsEqualTo(($"Line, {length}", $"Line, {length}"));
    }

    [Test]
    public async Task UnitSystem_ChangeForTableOfFaces_ChangesShownAndCopiedAreas(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenFacesAsync(desktop, cancellationToken);
        var metricAreas = FormatAreas(desktop, QuantityUnitSystem.Metric);
        var imperialAreas = FormatAreas(desktop, QuantityUnitSystem.Imperial);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        await window.WaitForSetAsync(metricAreas.Length, cancellationToken);
        var textsBefore = ReadTable();

        // Act
        SelectSettings(desktop, QuantityUnitSystem.Imperial);
        await window.WaitForSetAsync(metricAreas.Length, cancellationToken);
        window.ObjectTable.SelectAll();
        ConnectedDesktop.RunJobs();
        var copiedText = await window.Inspector.CreateCopyTextAsync(CopyFormat.ObjectName);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(textsBefore).Contains(metricAreas[0]).And.DoesNotContain(" SF");
            await Assert.That(ReadTable()).Contains(imperialAreas[0]).And.DoesNotContain(" m²");
            await Assert.That(copiedText!.Split(Environment.NewLine)).IsEquivalentTo(imperialAreas.Select(static area => $"PlanarFace, {area}"), CollectionOrdering.Matching);
        }

        string ReadTable()
        {
            return string.Join("; ", window.FindVisible<ObjectTableView>().Single().FindVisible<TextBlock>().Select(static text => text.VisibleText));
        }
    }

    private async Task<LookupWindow> OpenFacesAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await OpenSolidAsync(desktop, cancellationToken);
        window.GetMember("Faces").OpenCommand.Execute(null);
        await WaitAsync(desktop, window, cancellationToken);
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep: ItemsStep { HasContent: true, Rows.Count: > 0 } step } && step.Rows.All(static row => !row.IsUnread), cancellationToken);
        ConnectedDesktop.RunJobs();

        return window;
    }

    private Task<LookupWindow> OpenSolidAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        return OpenAsync(desktop, $"{desktop.Walls[0].Id}.Geometry[\"Active view\"][0]", cancellationToken);
    }

    private async Task<LookupWindow> OpenAsync(ConnectedDesktop desktop, string path, CancellationToken cancellationToken)
    {
        var openedObject = await desktop.GetService<ObjectReader>().OpenAsync(path, documentId: null, cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Resize(width: 1400, height: 1000);
        await WaitAsync(desktop, window, cancellationToken);
        window.Inspector.CurrentStep!.OpenTarget(new ObjectTarget { ObjectId = openedObject.ObjectId, Name = openedObject.Name }, isNewWindow: false);
        await WaitAsync(desktop, window, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        return window;
    }

    private Task WaitAsync(ConnectedDesktop desktop, LookupWindow window, CancellationToken cancellationToken)
    {
        return desktop.WaitForNextObjectAsync(window, _timeProvider, cancellationToken);
    }

    private static void SelectSettings(ConnectedDesktop desktop, QuantityUnitSystem unitSystem, int? decimalDigitCount = null)
    {
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { UnitSystem = unitSystem, DecimalDigitCount = decimalDigitCount });
    }

    private static IReadOnlyList<string> ReadAreas(LookupWindow window)
    {
        return [.. window.Inspector.CurrentStep!.Rows.Cast<ItemRow>().Select(static row => row.Content!.Description!)];
    }

    private static string ReadList(LookupWindow window)
    {
        return string.Join("; ", window.RowList.FindVisible<TextBlock>().Select(static text => text.VisibleText));
    }

    private static string[] FormatAreas(ConnectedDesktop desktop, QuantityUnitSystem unitSystem)
    {
        var units = ProjectUnits.Get(unitSystem);

        return [.. desktop.Walls[0].Geometry!.Solid!.Faces.Select(face => units.Convert(SampleQuantity.FromSquareMeters(face.Area)).Text)];
    }
}
