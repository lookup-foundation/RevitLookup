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
using Avalonia.VisualTree;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sections;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class CompleteContentDecoratorTests
{
    [Test]
    [Arguments(99, 0)]
    [Arguments(100, 100)]
    [Arguments(101, 100)]
    public async Task Child_AvailableWidth_IsCompleteOrAbsent(double availableWidth, double visibleWidth)
    {
        // Arrange
        var child = new Border { Child = new Border { Width = 100, Height = 20 } };
        var window = new Window { Content = new CompleteContentDecorator { Width = availableWidth, Child = child } };

        // Act
        window.Show();
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(child.Bounds.Width).IsEqualTo(visibleWidth);

        window.Close();
    }

    [Test]
    public async Task Title_WidthOfPanel_IsCompleteOrAbsent(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 800, height: 560);
        var title = FindTitle(window);

        // Act
        var completeWidth = title.Bounds.Width;
        window.Press(PhysicalKey.F4);
        var widthBesideDetails = title.Bounds.Width;
        window.Press(PhysicalKey.F4);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(completeWidth).IsGreaterThan(0).And.IsEqualTo(title.DesiredSize.Width);
            await Assert.That(widthBesideDetails).IsEqualTo(0);
            await Assert.That(title.Bounds.Width).IsEqualTo(completeWidth);
        }
    }

    [Test]
    [Arguments(Section.Model)]
    [Arguments(Section.Revit)]
    [Arguments(Section.Reference)]
    [Arguments(Section.Settings)]
    [Arguments(Section.About)]
    public async Task Title_NarrowWindow_IsComplete(Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.Open(section);
        window.Resize(width: 800, height: 560);

        // Assert
        var title = FindTitle(window);
        await Assert.That(title.Bounds.Width).IsGreaterThan(0).And.IsEqualTo(title.DesiredSize.Width);
    }

    private static TextBlock FindTitle(MainWindow window)
    {
        return (TextBlock)window.Layout.GetVisualDescendants().OfType<CompleteContentDecorator>().Single().Child!;
    }
}
