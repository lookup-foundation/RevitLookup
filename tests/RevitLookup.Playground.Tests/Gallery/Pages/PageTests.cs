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

using Avalonia.Styling;
using RevitLookup.Desktop.Testing.Headless;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Tests.Gallery.Pages;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class PageTests
{
    [Test]
    [MatrixDataSource]
    public async Task Open_EachPage_ShowsPageWithoutBindingErrors([Matrix("Project controls", "Project windows")] string category, [Matrix("Light", "Dark")] string theme)
    {
        // Arrange
        using var gallery = GalleryWindow.Open(theme is "Dark" ? ThemeVariant.Dark : ThemeVariant.Light);
        var items = gallery.Menu.MenuItems.Single(item => item.Header == category).Children;

        foreach (var item in items)
        {
            // Act
            var page = await gallery.OpenAsync(item);

            // Assert
            using (Assert.Multiple())
            {
                await Assert.That(page.IsEffectivelyVisible).IsTrue();
                await Assert.That(page.ActualThemeVariant.ToString()).IsEqualTo(theme);
            }
        }
    }
}
