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

using System.ComponentModel;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Windows;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Steps;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class PendingContentTests
{
    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    [Arguments(ComparisonLayout.List)]
    [Arguments(ComparisonLayout.Table)]
    [Arguments(ComparisonLayout.Charts)]
    public async Task Click_BranchInSlowRevit_ShowsBarsAfterDelay(ComparisonLayout layout, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await OpenDoorsAsync(desktop, layout, cancellationToken);
        var step = window.Comparison;
        window.Inspector.PropertyChanged += OnInspectorPropertyChanged;

        // Act
        window.Click(window.FindRow("Curtain Panels"));
        await window.WaitAsync(() => window.IsReplacing, cancellationToken);
        var barsBeforeDelay = window.FindVisible<Skeleton>().ToArray();
        var stepBeforeDelay = window.Inspector.CurrentStep;
        _timeProvider.Advance(ContentDelays.Replacement);
        await window.WaitAsync(() => !window.IsReplacing, cancellationToken);
        ConnectedDesktop.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(stepBeforeDelay).IsEqualTo(step);
            await Assert.That(barsBeforeDelay).IsEmpty();
            await Assert.That(window.Comparison.Target.Name).StartsWith("Curtain Panels");
            await Assert.That(window.FindVisible<Skeleton>()).IsNotEmpty();
        }

        void OnInspectorPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
        {
            // The window requests the content of the branch directly after this event. A dialog that opens later doesn't block the request
            if (eventArgs.PropertyName is nameof(InspectorViewModel.RequestedPath))
            {
                desktop.Addin.Revit.IsDialogOpen = true;
            }
        }
    }

    [Test]
    public async Task Click_BranchInFastRevit_ReplacesChartsWithoutBars(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await OpenDoorsAsync(desktop, ComparisonLayout.Charts, cancellationToken);
        var levels = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Levels");
        var barCounts = new List<int>();
        var cardCounts = new List<int>();
        window.LayoutUpdated += OnWindowLayoutUpdated;

        // Act
        window.Click(window.FindRow("Levels"));
        await window.WaitForSetAsync(levels.Count, cancellationToken);
        window.LayoutUpdated -= OnWindowLayoutUpdated;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(barCounts).IsNotEmpty().And.All(static count => count == 0);
            await Assert.That(cardCounts).All(static count => count > 0);
        }

        void OnWindowLayoutUpdated(object? sender, EventArgs eventArgs)
        {
            barCounts.Add(window.FindVisible<Skeleton>().Count());
            cardCounts.Add(window.FindVisible<ChartCardView>().Count());
        }
    }

    private static async Task<LookupWindow> OpenDoorsAsync(ConnectedDesktop desktop, ComparisonLayout layout, CancellationToken cancellationToken)
    {
        var doors = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors");
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1400, height: 1000);
        window.Inspector.Comparison.Layout = layout;
        await window.OpenBranchAsync("Doors", doors.Count, cancellationToken);

        return window;
    }
}
