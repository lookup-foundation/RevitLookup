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
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Inspector;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Appearance;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SegmentedTests
{
    [Test]
    [Arguments(Section.RevitIni, 1)]
    [Arguments(Section.Settings, 3)]
    public async Task Show_SmallestWindowWithMenu_HasEqualSegmentsWithWholeTexts(Section section, int controlCount, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenMenuAsync(cancellationToken);

        // Act
        window.Open(section);
        window.Resize(window.MinWidth, window.MinHeight);
        await window.WaitAsync(() => window.FindVisible<Segmented>().Count() == controlCount, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            foreach (var control in window.FindVisible<Segmented>())
            {
                await AssertEqualSegmentsAsync(control);
            }
        }
    }

    [Test]
    public async Task Show_FilterOfMembers_HasEqualSegmentsWithWholeTexts(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForSummaryAsync(cancellationToken);
        var button = window.FindVisible<Button>().Single(button => button.Flyout is Flyout { Content: MemberFilterView });

        // Act
        button.Flyout!.ShowAt(button);
        ConnectedDesktop.Settle();

        // Assert
        var controls = ((MemberFilterView)((Flyout)button.Flyout).Content!).FindVisible<Segmented>().ToArray();

        await Assert.That(controls).Count().IsEqualTo(2);

        using (Assert.Multiple())
        {
            foreach (var control in controls)
            {
                await AssertEqualSegmentsAsync(control);
            }
        }
    }

    // A stretched control distributes the remainder of its width, one pixel to each of the first segments
    private static async Task AssertEqualSegmentsAsync(Segmented control)
    {
        var segments = control.FindVisible<SegmentedItem>().ToArray();
        var texts = segments.SelectMany(segment => segment.FindVisible<TextBlock>()).ToArray();

        await Assert.That(segments.Max(segment => segment.Bounds.Width) - segments.Min(segment => segment.Bounds.Width)).IsLessThanOrEqualTo(1);
        await Assert.That(texts).All(text => !text.TextLayout.TextLines[0].HasCollapsed);
        await Assert.That(control.GetVisualParent<Control>()!.Bounds.Width).IsGreaterThanOrEqualTo(control.Bounds.Width);
    }
}
