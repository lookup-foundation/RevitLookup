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
using Avalonia.Styling;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Playground.Controls;
using RevitLookup.Desktop.Tests;
using RevitLookup.Playground.Gallery.Views.Pages.Controls;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Gallery.Tests.Pages;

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
        var items = gallery.Menu.MenuItems.Single(item => item.Header as string == category).Children;

        foreach (var item in items)
        {
            // Act
            var page = await gallery.OpenAsync(item);

            // Assert
            using (Assert.Multiple())
            {
                await Assert.That(page.IsEffectivelyVisible).IsTrue();
                await Assert.That(page.ActualThemeVariant.ToString()).IsEqualTo(theme);
                await Assert.That(item.Description).IsNotEmpty();
            }
        }
    }

    [Test]
    public async Task Open_EachControlPage_ShowsWidthOfSliderInXaml()
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var items = gallery.Menu.MenuItems.Single(static item => item.Header is "Project controls").Children;

        foreach (var item in items)
        {
            // Act
            var page = await gallery.OpenAsync(item);
            var slider = page.GetVisualDescendants().OfType<OptionSlider>().SingleOrDefault(static slider => slider.Header is "Width");

            // Assert
            if (slider is not null)
            {
                await Assert.That(slider.FindAncestorOfType<ControlExample>()!.XamlCode).Contains($"Width=\"{slider.Value}\"").Because($"the slider of {item.Header} starts with a multiple of its step");
            }
        }
    }

    [Test]
    [Arguments(nameof(FactsPage))]
    [Arguments(nameof(ReleaseNotesPage))]
    [Arguments(nameof(SectionLayoutPage))]
    [Arguments(nameof(ValueEditorPage))]
    [Arguments(nameof(ValuesPage))]
    public async Task Value_EachWidth_PreservesPositionOfSlider(string pageName)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var page = await gallery.OpenAsync(gallery.Menu.MenuItems.SelectMany(static item => item.Children).Single(item => item.PageType?.Name == pageName));
        var slider = page.GetVisualDescendants().OfType<OptionSlider>().Single(static slider => slider.Header is "Width");
        var originalPosition = slider.TranslatePoint(default, gallery.Window);

        foreach (var share in new[] { 0, 0.25, 0.5, 0.75, 1 })
        {
            // Act
            slider.Value = slider.Minimum + share * (slider.Maximum - slider.Minimum);
            GalleryWindow.Settle();

            // Assert
            await Assert.That(slider.TranslatePoint(default, gallery.Window)).IsEqualTo(originalPosition).Because("a slider moves only the content of its example");
        }
    }
}
