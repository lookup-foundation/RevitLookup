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
using Autodesk.Revit.DB;
using Avalonia.Controls;
using Avalonia.Input;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Units;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Values;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class UnitSystemTests
{
    private const string Height = "Unconnected Height";

    private const string MetricUnit = " (mm|m²|m³)";
    private const string ImperialUnit = "' - | SF| CF";

    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    public async Task UnitSystem_Change_AppliesToEachWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var firstWindow = await OpenAsync(desktop, desktop.Walls[0], cancellationToken);
        firstWindow.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        await firstWindow.WaitAsync(() => desktop.Windows.Count == 2, cancellationToken);
        foreach (var window in desktop.Windows)
        {
            window.Resize(width: 1400, height: 1000);
            await ShowHeightAsync(window, cancellationToken);
        }

        var textsBefore = desktop.Windows.Select(ReadHeight).ToArray();

        // Act
        SelectUnits(desktop, QuantityUnitSystem.Imperial);
        foreach (var window in desktop.Windows)
        {
            await window.WaitForMembersAsync(cancellationToken);
            await window.WaitForDetailsAsync(cancellationToken);
        }

        // Assert
        await Assert.That(textsBefore).IsEquivalentTo(Enumerable.Repeat(FormatHeight(desktop, QuantityUnitSystem.Metric), 2));
        await Assert.That(desktop.Windows.Select(ReadHeight)).IsEquivalentTo(Enumerable.Repeat(FormatHeight(desktop, QuantityUnitSystem.Imperial), 2));
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(10)]
    [Arguments(100)]
    public async Task UnitSystem_Change_ReplacesQuantitiesTogether(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenParametersAsync(desktop, cancellationToken);
        await desktop.ChangeDelayAsync(TimeSpan.FromMilliseconds(responseMilliseconds), cancellationToken);
        var recorder = new FrameRecorder<(string List, string Details)>(_timeProvider, () => (ReadList(window), DetailsFrame.Create(window).Texts));

        // Act
        recorder.Record(TimeSpan.FromSeconds(1), () => SelectUnits(desktop, QuantityUnitSystem.Imperial));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recorder.Frames).Count().IsEqualTo(2);
            await Assert.That(recorder.Frames[^1].Time).IsLessThanOrEqualTo(ContentDelays.Replacement);
            await Assert.That(recorder.Frames[^1].Content.List).Contains(FormatHeight(desktop, QuantityUnitSystem.Imperial).Row).And.DoesNotContain(" mm").And.DoesNotContain(" m²");
            await Assert.That(window.Members.Select(static member => member.PreviousText)).ContainsOnly(static text => text is null);
        }
    }

    [Test]
    [Arguments("Walls", 0, null, 0)]
    [Arguments("Walls", 0, null, 100)]
    [Arguments("Walls", 0, "Width", 0)]
    [Arguments("Walls", 0, "Width", 100)]
    [Arguments("Walls", 0, "WallType", 10)]
    [Arguments("Walls", 1, null, 10)]
    [Arguments("Rooms", 0, null, 10)]
    [Arguments("Sheets", 0, null, 10)]
    public async Task UnitSystem_Change_ReplacesDetailsOnce(string category, int index, string? memberName, int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenAsync(desktop, desktop.Addin.Revit.Session.ActiveDocument!.GetElements(category)[index], cancellationToken);
        if (memberName is not null)
        {
            window.Inspector.CurrentStep!.SelectedRow = window.GetMember(memberName);
            await WaitForDetailsAsync(window, cancellationToken);
        }

        await desktop.ChangeDelayAsync(TimeSpan.FromMilliseconds(responseMilliseconds), cancellationToken);
        var recorder = new FrameRecorder<(string Texts, Type? Picture)>(_timeProvider, () => ReadDetails(window));

        // Act
        recorder.Record(TimeSpan.FromSeconds(1), () => SelectUnits(desktop, QuantityUnitSystem.Imperial));

        // Assert
        var frames = recorder.Frames;

        using (Assert.Multiple())
        {
            await Assert.That(frames).Count().IsEqualTo(2);
            await Assert.That(frames[0].Content.Texts).Matches(MetricUnit);
            await Assert.That(frames[^1].Time).IsLessThanOrEqualTo(ContentDelays.Replacement);
            await Assert.That(frames[^1].Content.Texts).DoesNotMatch(MetricUnit);
            await Assert.That(frames[^1].Content.Texts).Matches(ImperialUnit);
            await Assert.That(frames[^1].Content.Picture).IsEqualTo(frames[0].Content.Picture);
        }
    }

    [Test]
    [Arguments("Parameters")]
    [Arguments("GetOrderedParameters()")]
    public async Task UnitSystem_Change_AppliesToEachListOfParameters(string memberName, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, desktop.Walls[0], cancellationToken);
        await window.OpenParametersAsync(cancellationToken, memberName);
        var textBefore = window.GetMember(Height).Text;

        // Act
        SelectUnits(desktop, QuantityUnitSystem.Imperial);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That((textBefore, window.GetMember(Height).Text)).IsEqualTo((FormatHeight(desktop, QuantityUnitSystem.Metric).Row, FormatHeight(desktop, QuantityUnitSystem.Imperial).Row));
    }

    [Test]
    [Arguments(QuantityUnitSystem.Project, QuantityUnitSystem.Imperial)]
    [Arguments(QuantityUnitSystem.Metric, QuantityUnitSystem.Metric)]
    public async Task UnitsOfProject_Change_AppliesOnlyToProjectUnits(QuantityUnitSystem unitSystem, QuantityUnitSystem expectedUnits, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        SelectUnits(desktop, unitSystem);
        var window = await OpenParametersAsync(desktop, cancellationToken);
        var inspector = window.Inspector;

        // Act
        await desktop.ChangeUnitsAsync(ProjectUnits.Imperial, cancellationToken);
        await window.WaitAsync(() => inspector.CurrentStep!.IsOutdated, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);
        await window.WaitForDetailsAsync(cancellationToken);

        // Assert
        await Assert.That(ReadHeight(window)).IsEqualTo(FormatHeight(desktop, expectedUnits));
    }

    [Test]
    public async Task UnitsOfProject_TwoProjects_ShowsUnitsOfEach(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var metricWall = desktop.Walls[0];
        var imperialWall = desktop.Addin.Revit.OpenDocument(ModelSize.Medium).Walls[0];
        await desktop.ChangeUnitsAsync(ProjectUnits.Imperial, cancellationToken);
        var heights = new List<(string Row, string Value, string InternalValue)>();

        // Act
        foreach (var wall in new[] { metricWall, imperialWall, metricWall })
        {
            var window = await OpenAsync(desktop, wall, cancellationToken);
            await ShowHeightAsync(window, cancellationToken);
            heights.Add(ReadHeight(window));
        }

        // Assert
        await Assert.That(heights).IsEquivalentTo([FormatHeight(metricWall, QuantityUnitSystem.Metric), FormatHeight(imperialWall, QuantityUnitSystem.Imperial), FormatHeight(metricWall, QuantityUnitSystem.Metric)], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(0)]
    [Arguments(100)]
    public async Task GoBack_UnitsChanged_NeverShowsPreviousUnits(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenParametersAsync(desktop, cancellationToken);
        window.Inspector.CurrentStep!.OpenTarget(new ObjectTarget { ObjectId = await OpenAsync(desktop, "WallType", cancellationToken), Name = "WallType" }, isNewWindow: false);
        await desktop.WaitForNextObjectAsync(window, _timeProvider, cancellationToken);
        SelectUnits(desktop, QuantityUnitSystem.Imperial);
        await desktop.WaitForNextObjectAsync(window, _timeProvider, cancellationToken);
        await desktop.ChangeDelayAsync(TimeSpan.FromMilliseconds(responseMilliseconds), cancellationToken);
        var recorder = new FrameRecorder<(int StepCount, string List)>(_timeProvider, () => (window.Inspector.Path.Count, ReadList(window)));

        // Act
        recorder.Record(TimeSpan.FromSeconds(1), () => window.Inspector.GoBackCommand.Execute(null));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recorder.Frames.Select(static frame => frame.Content.StepCount)).IsEquivalentTo([3, 2], CollectionOrdering.Matching);
            await Assert.That(recorder.Frames.Select(static frame => frame.Content.List)).ContainsOnly(static list => !list.Contains(" mm"));
            await Assert.That(recorder.Frames[^1].Content.List).Contains(FormatHeight(desktop, QuantityUnitSystem.Imperial).Row);
            await Assert.That(recorder.Frames[^1].Time).IsLessThanOrEqualTo(ContentDelays.Replacement);
        }
    }

    [Test]
    public async Task DecimalDigitCount_ImperialUnits_RoundsOnlyDecimalNumbers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(static settings => settings with { UnitSystem = QuantityUnitSystem.Imperial, DecimalDigitCount = 2 });
        var window = await OpenParametersAsync(desktop, cancellationToken);

        // Act
        var height = window.DetailsValues["Value"];
        await window.ShowMemberAsync("Area", cancellationToken);
        var area = window.DetailsValues["Value"];
        window.Inspector.GoBackCommand.Execute(null);
        await window.WaitForMembersAsync(cancellationToken);
        await window.ShowMemberAsync("Width", cancellationToken);

        // Assert
        var width = ((Wall)desktop.Walls[0].Object).Width;

        using (Assert.Multiple())
        {
            await Assert.That(height).IsEqualTo(FormatHeight(desktop, QuantityUnitSystem.Imperial).Row);
            await Assert.That(area).Matches(@"^\d+\.\d{2} SF$");
            await Assert.That(window.DetailsValues["Length"]).IsEqualTo(ProjectUnits.Imperial.Convert(new SampleQuantity(width, QuantityKind.Length)).Text);
            await Assert.That(window.DetailsValues["Area"]).IsEqualTo(string.Create(CultureInfo.InvariantCulture, $"{width:0.##} SF"));
            await Assert.That(window.DetailsValues["Angle"]).IsEqualTo(string.Create(CultureInfo.InvariantCulture, $"{double.RadiansToDegrees(width):0.##}°"));
        }
    }

    [Test]
    [Arguments(QuantityUnitSystem.Imperial)]
    [Arguments(QuantityUnitSystem.Metric)]
    public async Task Copy_Quantity_TakesShownUnits(QuantityUnitSystem unitSystem, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        SelectUnits(desktop, unitSystem);
        var window = await OpenParametersAsync(desktop, cancellationToken);

        // Act
        var text = await window.Inspector.CreateCopyTextAsync(format: null);

        // Assert
        await Assert.That(text).IsEqualTo(FormatHeight(desktop, unitSystem).Row);
    }

    private static async Task<string> OpenAsync(ConnectedDesktop desktop, string memberPath, CancellationToken cancellationToken)
    {
        var value = await desktop.GetService<ObjectReader>().OpenAsync($"{desktop.Walls[0].Id}.{memberPath}", documentId: null, cancellationToken);

        return value.ObjectId;
    }

    private async Task<LookupWindow> OpenParametersAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await OpenAsync(desktop, desktop.Walls[0], cancellationToken);
        await ShowHeightAsync(window, cancellationToken);

        return window;
    }

    private async Task ShowHeightAsync(LookupWindow window, CancellationToken cancellationToken)
    {
        await window.OpenParametersAsync(cancellationToken);
        window.GetMember(Height).Find();
        await WaitForDetailsAsync(window, cancellationToken);
    }

    private async Task<LookupWindow> OpenAsync(ConnectedDesktop desktop, SampleElement element, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, element);
        window.Resize(width: 1400, height: 1000);
        await window.WaitForMembersAsync(cancellationToken);
        await WaitForDetailsAsync(window, cancellationToken);

        return window;
    }

    private async Task WaitForDetailsAsync(LookupWindow window, CancellationToken cancellationToken)
    {
        _timeProvider.Advance(ContentDelays.Request);
        await window.WaitForDetailsAsync(cancellationToken);
        ConnectedDesktop.RunJobs();
    }

    private static void SelectUnits(ConnectedDesktop desktop, QuantityUnitSystem unitSystem)
    {
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { UnitSystem = unitSystem });
    }

    private static (string Row, string Value, string InternalValue) FormatHeight(ConnectedDesktop desktop, QuantityUnitSystem unitSystem)
    {
        return FormatHeight(desktop.Walls[0], unitSystem);
    }

    private static (string Row, string Value, string InternalValue) FormatHeight(SampleElement wall, QuantityUnitSystem unitSystem)
    {
        var height = (SampleQuantity)wall.GetParameter("WALL_USER_HEIGHT_PARAM").Value!;
        var text = ProjectUnits.Get(unitSystem).Convert(height).Text;

        return (text, text, height.InternalValue.ToString(CultureInfo.InvariantCulture));
    }

    private static (string Row, string Value, string InternalValue) ReadHeight(LookupWindow window)
    {
        ConnectedDesktop.RunJobs();

        return (window.GetMember(Height).Text!, window.DetailsValues["Value"], window.DetailsValues["Internal units"]);
    }

    private static (string Texts, Type? Picture) ReadDetails(LookupWindow window)
    {
        return (string.Join("; ", window.DetailsTexts), DetailsFrame.Create(window).Picture);
    }

    private static string ReadList(LookupWindow window)
    {
        return string.Join("; ", window.RowList.FindVisible<ListBoxItem>().Where(static item => item.Content is MemberRow).SelectMany(static item => item.FindVisible<TextBlock>()).Select(static text => text.VisibleText));
    }
}
