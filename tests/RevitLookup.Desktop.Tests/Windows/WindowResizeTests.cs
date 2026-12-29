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

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.RevitIni;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Events;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Tests.Reference;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Editing;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Windows;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class WindowResizeTests
{
    private const int MinWidth = 800;
    private const int MaxWidth = 1400;
    private const int MinHeight = 560;
    private const int MaxHeight = 900;

    // A prime number, so the sizes have each remainder of the division by the number of columns that share the width
    private const int SizeStep = 7;
    private const double Tolerance = 0.001;
    private readonly FakeTimeProvider _timeProvider = new();

    /// <summary>
    ///     Specifies the content of the window during the change of the size.
    /// </summary>
    internal enum WindowContent
    {
        Members,
        MembersWithDetails,
        MembersWithMenu,
        ParametersWithPin,
        ComparisonList,
        ComparisonListWithDetails,
        ComparisonListWithMenu,
        ComparisonTable,
        ComparisonTableWithDetails,
        ComparisonCharts,
        ComparisonChartsWithDetails,
        Revit,
        MembersInReference,
        Reference,
        ReferenceWithDetails,
        ReferenceWithMenu,
        RevitIni,
        RevitIniWithMenu,
        RevitIniWithChange,
        Events,
        EventsWithMenu
    }

    [Test]
    [Arguments(WindowContent.Members)]
    [Arguments(WindowContent.MembersWithDetails)]
    [Arguments(WindowContent.MembersWithMenu)]
    [Arguments(WindowContent.ParametersWithPin)]
    [Arguments(WindowContent.ComparisonList)]
    [Arguments(WindowContent.ComparisonListWithDetails)]
    [Arguments(WindowContent.ComparisonListWithMenu)]
    [Arguments(WindowContent.ComparisonTable)]
    [Arguments(WindowContent.ComparisonTableWithDetails)]
    [Arguments(WindowContent.ComparisonCharts)]
    [Arguments(WindowContent.ComparisonChartsWithDetails)]
    [Arguments(WindowContent.Revit)]
    [Arguments(WindowContent.MembersInReference)]
    [Arguments(WindowContent.Reference)]
    [Arguments(WindowContent.ReferenceWithDetails)]
    [Arguments(WindowContent.ReferenceWithMenu)]
    [Arguments(WindowContent.RevitIni)]
    [Arguments(WindowContent.RevitIniWithMenu)]
    [Arguments(WindowContent.RevitIniWithChange)]
    [Arguments(WindowContent.Events)]
    [Arguments(WindowContent.EventsWithMenu)]
    public async Task Width_GrowsAndShrinks_HasOneLayoutForEachWidth(WindowContent content, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await RequestWindowAsync(desktop, content, cancellationToken);
        var widths = Enumerable.Sequence(MinWidth, MaxWidth, SizeStep).ToArray();

        // Act
        var growth = widths.ToDictionary(width => width, width => ReadLayout(window, width, MinHeight));
        var shrinkage = widths.Reverse().ToDictionary(width => width, width => ReadLayout(window, width, MinHeight));

        // Assert
        await Assert.That(FindDifferences(growth, shrinkage)).IsEmpty();
    }

    [Test]
    [Arguments(WindowContent.Members)]
    [Arguments(WindowContent.MembersWithDetails)]
    public async Task Height_GrowsAndShrinks_HasOneLayoutForEachHeight(WindowContent content, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await RequestWindowAsync(desktop, content, cancellationToken);
        var heights = Enumerable.Sequence(MinHeight, MaxHeight, SizeStep).ToArray();

        // Act
        var growth = heights.ToDictionary(height => height, height => ReadLayout(window, MinWidth, height));
        var shrinkage = heights.Reverse().ToDictionary(height => height, height => ReadLayout(window, MinWidth, height));

        // Assert
        await Assert.That(FindDifferences(growth, shrinkage)).IsEmpty();
    }

    [Test]
    [Arguments(WindowContent.Members, 1100)]
    [Arguments(WindowContent.MembersWithDetails, 958)]
    [Arguments(WindowContent.MembersWithMenu, 1236)]
    [Arguments(WindowContent.ParametersWithPin, 1100)]
    [Arguments(WindowContent.ComparisonList, 1100)]
    [Arguments(WindowContent.ComparisonListWithDetails, 958)]
    [Arguments(WindowContent.ComparisonTable, 1100)]
    [Arguments(WindowContent.ComparisonTableWithDetails, 958)]
    [Arguments(WindowContent.ComparisonCharts, 1100)]
    [Arguments(WindowContent.Revit, 1100)]
    [Arguments(WindowContent.MembersInReference, 1100)]
    [Arguments(WindowContent.Reference, 1100)]
    [Arguments(WindowContent.RevitIni, MinWidth)]
    [Arguments(WindowContent.Events, 1050)]
    public async Task Width_GrowsByOnePixel_MovesNoTextBackOrFurther(WindowContent content, int breakpoint, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await RequestWindowAsync(desktop, content, cancellationToken);
        var places = ReadPlaces(window);
        var movements = new List<string>();

        // A line of cards rounds the place and the width of its last card separately
        var maxMovement = content is WindowContent.ComparisonCharts ? 2 : 1;

        // Act
        for (var width = MinWidth + 1; width <= MaxWidth; width++)
        {
            Arrange(window, width, MinHeight);
            var nextPlaces = ReadPlaces(window);

            // At this width, the details appear beside the content, or the values of the open details move beside their names
            if (width != breakpoint)
            {
                movements.AddRange(nextPlaces.Where(place => places.TryGetValue(place.Key, out var start) && (place.Value - start < -Tolerance || place.Value - start > maxMovement + Tolerance)).Select(place => $"{place.Key.Text} at {width}: {places[place.Key]} to {place.Value}"));
            }

            places = nextPlaces;
        }

        // Assert
        await Assert.That(movements).IsEmpty();
    }

    [Test]
    [Arguments(Section.Model)]
    [Arguments(Section.Revit)]
    [Arguments(Section.Reference)]
    [Arguments(Section.Modules)]
    [Arguments(Section.RevitIni)]
    [Arguments(Section.Settings)]
    public async Task OpenMenu_SmallestWindow_ShowsCompletePrompts(Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Open(section);

        // Act
        window.Resize(MinWidth, MinHeight);
        await window.OpenMenuAsync(cancellationToken);

        // Assert
        var cutPrompts = window.FindVisible<TextBlock>().Where(text => text.Text is { Length: > 0 } && text.FindAncestorOfType<TextBox>()?.PlaceholderText == text.Text && text.Bounds.Width > text.FindAncestorOfType<ScrollViewer>()!.Viewport.Width);
        await Assert.That(cutPrompts.Select(static text => text.Text)).IsEmpty();
    }

    // The clock stops after the preparation. During the resize, no pause of the window ends and no response of Revit arrives.
    private async Task<MainWindow> RequestWindowAsync(ConnectedDesktop desktop, WindowContent content, CancellationToken cancellationToken)
    {
        desktop.Addin.Revit.Delay = TimeSpan.FromMilliseconds(1);
        var preparation = content switch
        {
            WindowContent.ComparisonList or WindowContent.ComparisonListWithDetails or WindowContent.ComparisonListWithMenu => PrepareComparisonAsync(desktop, ComparisonLayout.List, content, cancellationToken),
            WindowContent.ComparisonTable or WindowContent.ComparisonTableWithDetails => PrepareComparisonAsync(desktop, ComparisonLayout.Table, content, cancellationToken),
            WindowContent.ComparisonCharts or WindowContent.ComparisonChartsWithDetails => PrepareComparisonAsync(desktop, ComparisonLayout.Charts, content, cancellationToken),
            _ => PrepareAsync(desktop, content, cancellationToken)
        };
        await ConnectedDesktop.WaitAsync(() =>
        {
            _timeProvider.Advance(desktop.Addin.Revit.Delay);

            return preparation.IsCompleted;
        }, cancellationToken);

        return await preparation;
    }

    private static async Task<MainWindow> PrepareAsync(ConnectedDesktop desktop, WindowContent content, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await WaitForContentAsync(window, cancellationToken);

        switch (content)
        {
            case WindowContent.MembersWithDetails:
                window.Resize(MinWidth, MinHeight);
                window.Press(PhysicalKey.F4);
                break;
            case WindowContent.MembersWithMenu:
                await window.OpenMenuAsync(cancellationToken);
                break;
            case WindowContent.ParametersWithPin:
                await window.OpenParametersAsync(cancellationToken);
                window.GetMember("Comments").TogglePinCommand.Execute(null);
                await WaitForContentAsync(window, cancellationToken);
                break;
            case WindowContent.Revit:
                window.Open(Section.Revit);
                await window.WaitForRowsAsync(cancellationToken);
                window.Click(window.FindRows()[0]);
                await WaitForContentAsync(window, cancellationToken);
                break;
            case WindowContent.MembersInReference:
                await window.OpenReferenceAsync(cancellationToken);
                await window.OpenMembersAsync("BuiltInCategory.OST_Walls", cancellationToken);
                await window.WaitAsync(() => window.Reference is { HasElementsOfObject: true, Elements.IsCounting: false }, cancellationToken);
                break;
            case WindowContent.Reference:
                await window.OpenReferenceAsync(cancellationToken);
                break;
            case WindowContent.ReferenceWithDetails:
                await window.OpenReferenceAsync(cancellationToken);
                window.Resize(MinWidth, MinHeight);
                window.Press(PhysicalKey.F4);
                break;
            case WindowContent.ReferenceWithMenu:
                await window.OpenReferenceAsync(cancellationToken);
                await window.OpenMenuAsync(cancellationToken);
                break;
            case WindowContent.RevitIni:
                await OpenRevitIniAsync(window, cancellationToken);
                break;
            case WindowContent.RevitIniWithMenu:
                await OpenRevitIniAsync(window, cancellationToken);
                await window.OpenMenuAsync(cancellationToken);
                break;
            case WindowContent.RevitIniWithChange:
                var viewModel = await OpenRevitIniAsync(window, cancellationToken);
                viewModel.SetValue(viewModel.Rows[0], "17");
                break;
            case WindowContent.Events:
                await RecordEventsAsync(desktop, window, cancellationToken);
                break;
            case WindowContent.EventsWithMenu:
                await RecordEventsAsync(desktop, window, cancellationToken);
                await window.OpenMenuAsync(cancellationToken);
                break;
        }

        window.Resize(MinWidth, MinHeight);

        return window;
    }

    private static async Task WaitForContentAsync(MainWindow window, CancellationToken cancellationToken)
    {
        await window.WaitForSummaryAsync(cancellationToken);
        await window.WaitForDetailsAsync(cancellationToken);
    }

    private static async Task<MainWindow> PrepareComparisonAsync(ConnectedDesktop desktop, ComparisonLayout layout, WindowContent content, CancellationToken cancellationToken)
    {
        const int objectCount = 20;

        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(objectCount)]);
        await window.WaitForSetAsync(objectCount, cancellationToken);
        window.Inspector.Comparison.Layout = layout;
        ConnectedDesktop.Settle();

        switch (content)
        {
            case WindowContent.ComparisonListWithMenu:
                await window.OpenMenuAsync(cancellationToken);
                break;
            case WindowContent.ComparisonListWithDetails or WindowContent.ComparisonTableWithDetails or WindowContent.ComparisonChartsWithDetails:
                window.Resize(MinWidth, MinHeight);
                window.Press(PhysicalKey.F4);
                break;
        }

        window.Resize(MinWidth, MinHeight);

        return window;
    }

    private static async Task<RevitIniViewModel> OpenRevitIniAsync(MainWindow window, CancellationToken cancellationToken)
    {
        window.Open(Section.RevitIni);
        await window.WaitAsync(() => window.FindVisible<DataGridRow>().Any(), cancellationToken);

        return (RevitIniViewModel)window.FindVisible<RevitIniView>().Single().DataContext!;
    }

    private static async Task RecordEventsAsync(ConnectedDesktop desktop, MainWindow window, CancellationToken cancellationToken)
    {
        await window.RecordEventsAsync(desktop, cancellationToken);

        // The details would change the content above the panel at another width
        window.Resize(MaxWidth, MinHeight);
        window.Press(PhysicalKey.F4);
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        ModelCommands.RenumberDoors(desktop.Addin.Revit);
        await window.WaitForEventsAsync(count: 4, cancellationToken);
    }

    // During a resize, a person sees the result of one layout pass for each size.
    // The window receives the size in a job with the highest priority.
    private static void Arrange(MainWindow window, int width, int height)
    {
        window.Width = width;
        window.Height = height;
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs(DispatcherPriority.Send);

        if (window.Bounds.Size != new Size(width, height))
        {
            throw new InvalidOperationException($"The window has the size {window.Bounds.Size} in place of {width}, {height}");
        }
    }

    private static IEnumerable<string> FindDifferences(Dictionary<int, HashSet<(string? Text, Rect Place)>> growth, Dictionary<int, HashSet<(string? Text, Rect Place)>> shrinkage)
    {
        return growth.SelectMany(layout => layout.Value.Except(shrinkage[layout.Key]).Concat(shrinkage[layout.Key].Except(layout.Value)).Select(text => $"{text.Text} at {layout.Key}: {text.Place}"));
    }

    private static HashSet<(string? Text, Rect Place)> ReadLayout(MainWindow window, int width, int height)
    {
        Arrange(window, width, height);

        return FindTexts(window).Select(text => (text.VisibleText, window.GetPlace(text))).ToHashSet();
    }

    private static Dictionary<(TextBlock Source, string? Text), double> ReadPlaces(MainWindow window)
    {
        return FindTexts(window).ToDictionary(text => (text, text.VisibleText), text => window.GetPlace(text).X + text.TextLayout.TextLines[0].Start);
    }

    private static IEnumerable<TextBlock> FindTexts(MainWindow window)
    {
        return window.FindVisible<TextBlock>().Where(text => !string.IsNullOrEmpty(text.VisibleText) && text.Bounds.Width > 0 && IsInsideViewport(text, window));
    }

    // A list also creates rows outside its visible part, and their number depends on the previous size
    private static bool IsInsideViewport(TextBlock text, MainWindow window)
    {
        var place = window.GetPlace(text);

        return text.GetVisualAncestors().OfType<ScrollViewer>().All(viewer => window.GetPlace(viewer).Intersects(place));
    }
}
