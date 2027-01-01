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
using Avalonia.Styling;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Testing.Headless;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Gallery.Emulators;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Testing.Timing;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Tests.Gallery.Emulators;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class PageWindowTests
{
    [Test]
    public async Task ShowSection_AnotherVersionOfRevit_ReplacesWindow(CancellationToken cancellationToken)
    {
        // Arrange
        var windows = new List<LookupWindow>();
        using var handler = Window.WindowOpenedEvent.AddClassHandler<LookupWindow>((window, _) => windows.Add(window));
        IReadOnlyList<bool> visibleWindows;

        // Act
        using (var gallery = GalleryWindow.Open(ThemeVariant.Light))
        {
            var page = gallery.Services.GetRequiredService<PageWindow>();
            await page.ShowSectionAsync(revitVersion: 2026, ModelSize.Empty, Section.Model);
            await Polling.WaitUntilAsync(() => windows is [{ IsVisible: true }], cancellationToken);
            await page.ShowSectionAsync(revitVersion: 2027, ModelSize.Empty, Section.Model);
            await Polling.WaitUntilAsync(() => windows is [_, { IsVisible: true }], cancellationToken);
            visibleWindows = [.. windows.Select(static window => window.IsVisible)];
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(visibleWindows).IsEquivalentTo([false, true], CollectionOrdering.Matching);
            await Assert.That(windows.Any(static window => window.IsVisible)).IsFalse().Because("the end of the gallery closes the window");
        }
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ShowSection_GalleryWithTheme_OpensWindowWithSameTheme(bool isDark, CancellationToken cancellationToken)
    {
        // Arrange
        var theme = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
        var themes = new List<ThemeVariant>();
        using var gallery = GalleryWindow.Open(theme);
        using var handler = Window.WindowOpenedEvent.AddClassHandler<LookupWindow>((window, _) => themes.Add(window.ActualThemeVariant));

        // Act
        await gallery.Services.GetRequiredService<PageWindow>().ShowSectionAsync(revitVersion: 2027, ModelSize.Empty, Section.Model);
        await Polling.WaitUntilAsync(() => themes.Count > 0, cancellationToken);

        // Assert
        await Assert.That(themes).IsEquivalentTo([theme]);
    }
}
