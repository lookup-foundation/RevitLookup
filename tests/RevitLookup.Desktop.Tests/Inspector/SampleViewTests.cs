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

using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SampleViewTests
{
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
        await desktop.OpenSampleAsync();
        await window.WaitAsync(() => window.ViewModel.Section is Section.Application, cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);

        if (number > 1)
        {
            await window.SelectAsync(window.FindRow($"Sample {number}"), cancellationToken);
            await window.WaitForObjectAsync(cancellationToken);
        }

        return window;
    }
}
