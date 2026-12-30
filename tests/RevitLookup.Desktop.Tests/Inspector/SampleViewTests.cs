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
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector;

/// <summary>
///     Opens the samples of the emulated Revit as a person.
/// </summary>
[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SampleViewTests
{
    [Test]
    public async Task Click_SeveralSamples_ShowsEqualAndDifferentValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSampleAsync(desktop, cancellationToken);

        // Act
        window.Click(window.FindRow("Sample 1"));
        await window.SelectAsync(window.FindRow("Sample 3"), cancellationToken, RawInputModifiers.Shift);
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.GetComparedRow("Text").Values.IsDifferent).IsTrue();
            await Assert.That(window.GetComparedRow("Opaque").Values.IsDifferent).IsTrue();
            await Assert.That(window.GetComparedRow("Black").Values.IsDifferent).IsFalse();
            await Assert.That(window.GetComparedRow("MissingObject").Values.IsDifferent).IsFalse();
        }
    }

    [Test]
    [Arguments(1, "10", "[9]")]
    [Arguments(2, "1,000", "[999]")]
    [Arguments(3, "10,000", "[9999]")]
    public async Task ScrollToEnd_Sample_ShowsLastItemAfterMembers(int number, string expectedCount, string expectedName, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSampleAsync(desktop, cancellationToken, number);
        var firstRows = window.VisibleRows.Take(2).Select(static row => row.Name).ToArray();

        // Act
        var scrollViewer = window.RowList.FindVisible<ScrollViewer>().First();
        scrollViewer.ScrollToEnd();
        await window.WaitAsync(() => window.VisibleRows is [.., ItemRow { IsUnread: false }], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.VisibleRows[^1].Name).IsEqualTo(expectedName);
            await Assert.That(window.Inspector.CurrentStep!.Rows.OfType<GroupRow>().Last().CountText).IsEqualTo(expectedCount);
            await Assert.That(firstRows).DoesNotContain("Items");
        }
    }

    [Test]
    public async Task Search_LargestSample_ShowsLastItem(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSampleAsync(desktop, cancellationToken, number: 3);
        var step = window.Inspector.CurrentStep!;

        // Act
        step.SearchText = "Item 10000";
        await window.WaitAsync(() => step.Rows.OfType<ItemRow>().Count() == 1, cancellationToken);

        // Assert
        await Assert.That(step.Rows.Select(static row => row.Name)).IsEquivalentTo(["Items", "[9999]"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("Opaque", 255, "0xFFEFA7AE")]
    [Arguments("SemiTransparent", 128, "0x80EFA7AE")]
    [Arguments("Transparent", 0, "0x00FFFFFF")]
    public async Task Open_ColorOfSample_ShowsSwatchWithAlphaAndObject(string name, int expectedAlpha, string expectedInteger, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSampleAsync(desktop, cancellationToken);
        await window.WaitAsync(() => !window.GetMember(name).IsUnread, cancellationToken);

        // Act
        window.Select(name);
        await window.WaitAsync(() => window.Details.FindVisible<ColorSwatch>().Any(), cancellationToken);
        var rowColor = window.FindListRow(name).FindVisible<ColorSwatch>().Single().Color;
        var pictureColor = window.Details.FindVisible<ColorSwatch>().Single().Color;
        window.GetMember(name).OpenCommand.Execute(null);
        await window.WaitAsync(() => window.Inspector.Path.Count is 2, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((int)rowColor!.Value.A).IsEqualTo(expectedAlpha);
            await Assert.That(pictureColor).IsEqualTo(rowColor);
            await Assert.That(window.Inspector.Path.Select(static step => step.Target.Name)).IsEquivalentTo(["Sample 1", name], CollectionOrdering.Matching);
            await Assert.That(window.GetMember("HEX int()").Text).IsEqualTo(expectedInteger);
        }
    }

    [Test]
    [Arguments("SolidBrush", 255)]
    [Arguments("TranslucentBrush", 128)]
    [Arguments("FrozenBrush", 255)]
    public async Task Open_BrushOfSample_ShowsSwatchWithOpacityAndBrush(string name, int expectedAlpha, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSampleAsync(desktop, cancellationToken);
        await window.WaitAsync(() => !window.GetMember(name).IsUnread, cancellationToken);

        // Act
        window.Select(name);
        await window.WaitAsync(() => window.Details.FindVisible<ColorSwatch>().Any(), cancellationToken);
        var rowColor = window.FindListRow(name).FindVisible<ColorSwatch>().Single().Color;
        var pictureColor = window.Details.FindVisible<ColorSwatch>().Single().Color;
        window.GetMember(name).OpenCommand.Execute(null);
        await window.WaitAsync(() => window.Inspector.Path.Count is 2, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((int)rowColor!.Value.A).IsEqualTo(expectedAlpha);
            await Assert.That(pictureColor).IsEqualTo(rowColor);
            await Assert.That(window.OpenedObject!.Type).IsEqualTo("System.Windows.Media.SolidColorBrush");
        }
    }

    private static async Task<MainWindow> OpenSampleAsync(ConnectedDesktop desktop, CancellationToken cancellationToken, int number = 1)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1400, height: 1000);
        await desktop.Addin.Window.OpenAsync([desktop.Addin.EntryPoints.GetFirstSample()]);
        await window.WaitAsync(() => window.ViewModel.Section is Section.Revit, cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);

        if (number > 1)
        {
            await window.SelectAsync(window.FindRow($"Sample {number}"), cancellationToken);
            await window.WaitForObjectAsync(cancellationToken);
        }

        return window;
    }
}
