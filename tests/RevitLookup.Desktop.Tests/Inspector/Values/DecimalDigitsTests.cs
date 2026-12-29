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
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Tests.Events;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.Playground.Revit.Sessions;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Values;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class DecimalDigitsTests
{
    private const string CompleteWidth = "0.4068241469816273";

    [Test]
    public async Task DecimalDigitCount_Change_UpdatesListAndDetailsOfEachWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        await window.WaitAsync(() => desktop.Windows.Count == 2, cancellationToken);
        foreach (var openWindow in desktop.Windows)
        {
            openWindow.Resize(width: 1400, height: 860);
            await openWindow.WaitForMembersAsync(cancellationToken);
            await openWindow.ShowMemberAsync("Width", cancellationToken);
        }

        var textsBefore = desktop.Windows.Select(static openWindow => (ReadRow(openWindow, "Width"), openWindow.Facts["Value"])).ToArray();

        // Act
        SetDigitCount(desktop, 2);

        // Assert
        await Assert.That(textsBefore).All(static texts => texts is (CompleteWidth, CompleteWidth));
        await Assert.That(desktop.Windows.Select(static openWindow => (ReadRow(openWindow, "Width"), openWindow.Facts["Value"]))).All(static texts => texts is ("0.41", "0.41"));
    }

    [Test]
    public async Task DecimalDigitCount_Change_PreservesTimeAndMemory(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        await window.WaitForSummaryAsync(cancellationToken);
        var slowestMember = profiler.Members[0];
        await window.ShowMemberAsync(slowestMember.Name, cancellationToken);
        var textsBefore = ReadPerformance();

        // Act
        SetDigitCount(desktop, 0);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(textsBefore).Contains(static text => text.Contains('.'));
            await Assert.That(ReadPerformance()).IsEquivalentTo(textsBefore, CollectionOrdering.Matching);
        }

        string[] ReadPerformance()
        {
            return [window.Facts["Time"], window.Facts["Allocated size"], slowestMember.TimeText, slowestMember.MemoryText!, window.Inspector.CurrentStep!.Status];
        }
    }

    [Test]
    public async Task DecimalDigitCount_Quantity_RoundsValueAndInternalValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        await window.OpenParametersAsync(cancellationToken);
        await window.ShowMemberAsync("Volume", cancellationToken);

        // Act
        SetDigitCount(desktop, 1);

        // Assert
        var volume = ProjectUnits.Metric.Convert((SampleQuantity)SampleParameter.Find(desktop.Walls[0].Parameters, "HOST_VOLUME_COMPUTED")!.Value.Value!);

        await Assert.That(window.Facts["Value"]).IsEqualTo(string.Create(CultureInfo.InvariantCulture, $"{volume.Value:0.#} m³"));
        await Assert.That(window.Facts["Internal units"]).IsEqualTo(string.Create(CultureInfo.InvariantCulture, $"{volume.InternalValue:0.#}"));
    }

    [Test]
    public async Task Copy_RoundedNumber_TakesAllDigitsOfWholeText(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        SetDigitCount(desktop, 2);
        var window = await OpenWallAsync(desktop, cancellationToken);
        await window.ShowMemberAsync("Width", cancellationToken);
        var fact = window.Details.FindVisible<SelectableTextBlock>().Single(static text => text.DataContext is Fact { Name: "Value" });

        // Act
        fact.SelectAll();
        fact.Copy();
        ConnectedDesktop.Settle();
        var wholeText = await window.Clipboard!.TryGetTextAsync();
        fact.SelectionStart = 2;
        fact.Copy();
        ConnectedDesktop.Settle();
        var selectedText = await window.Clipboard!.TryGetTextAsync();

        // Assert
        await Assert.That(wholeText).IsEqualTo(CompleteWidth);
        await Assert.That(selectedText).IsEqualTo("41");
    }

    [Test]
    public async Task Copy_RoundedConversion_TakesAllDigitsWithUnit(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        SetDigitCount(desktop, 2);
        var window = await OpenWallAsync(desktop, cancellationToken);
        await window.ShowMemberAsync("Width", cancellationToken);
        var fact = window.Details.FindVisible<SelectableTextBlock>().Single(static text => text.DataContext is Fact { Name: "Area" });
        var visibleText = window.Facts["Area"];

        // Act
        fact.SelectAll();
        fact.Copy();
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(visibleText).IsEqualTo("0.04 m²");
        await Assert.That(await window.Clipboard!.TryGetTextAsync()).IsEqualTo("0.0377952 m²");
    }

    [Test]
    public async Task DecimalDigitCount_SmallNumber_ShowsItsFirstDigits(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Addin.Revit.Session.Application);
        window.Resize(width: 1400, height: 860);
        await window.WaitForMembersAsync(cancellationToken);
        await window.ShowMemberAsync("VertexTolerance", cancellationToken);

        // Act
        SetDigitCount(desktop, 2);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(ReadRow(window, "VertexTolerance")).IsEqualTo("0.00052");
            await Assert.That(window.Facts["Value"]).IsEqualTo("0.00052");
            await Assert.That(window.Facts["Area"]).IsEqualTo("4.9E-05 m²");
        }
    }

    [Test]
    [Arguments(CompleteWidth, new[] { "Width" })]
    [Arguments("0.41", new[] { "Width" })]
    [Arguments("0.40682", new string[0])]
    public async Task Search_RoundedNumber_FindsVisibleTextAndAllDigits(string searchText, string[] expectedNames, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        SetDigitCount(desktop, 2);
        var window = await OpenWallAsync(desktop, cancellationToken);

        // Act
        window.Inspector.CurrentStep!.SearchText = searchText;
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.Members.Select(static member => member.Name)).IsEquivalentTo(expectedNames);
    }

    [Test]
    [Arguments(0.52, "0.41")]
    [Arguments(0.4101, CompleteWidth)]
    public async Task Refresh_ChangedNumber_ShowsDifferentPreviousText(double width, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        SetDigitCount(desktop, 2);
        var window = await OpenWallAsync(desktop, cancellationToken);
        await window.ShowMemberAsync("Width", cancellationToken);
        var wall = desktop.Addin.Revit.Session.Document!.Walls[0];
        desktop.Addin.Revit.Commit(() =>
        {
            wall.Write("Width", SampleValues.Number(width));

            return new ModelTransaction { Name = "Modify element attributes", ModifiedElements = [wall] };
        });

        // Act
        window.Press(PhysicalKey.F5);
        await window.WaitAsync(() => window.GetMember("Width").PreviousText is not null && window.Facts.ContainsKey("Previous value"), cancellationToken);

        // Assert
        await Assert.That(window.GetMember("Width").RoundedPreviousText).IsEqualTo(expectedText);
        await Assert.That(window.Facts["Previous value"]).IsEqualTo(expectedText);
    }

    private static async Task<MainWindow> OpenWallAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        desktop.Walls[0].Write("Width", SampleValues.Number(double.Parse(CompleteWidth, CultureInfo.InvariantCulture)));
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Resize(width: 1400, height: 860);
        await window.WaitForMembersAsync(cancellationToken);

        return window;
    }

    private static void SetDigitCount(ConnectedDesktop desktop, int digitCount)
    {
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { DecimalDigitCount = digitCount });
        ConnectedDesktop.Settle();
    }

    private static string? ReadRow(MainWindow window, string name)
    {
        return window.FindListRow(name).FindVisible<TextBlock>().Select(static text => text.Text).First(text => double.TryParse(text, CultureInfo.InvariantCulture, out _));
    }
}
