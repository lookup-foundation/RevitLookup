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
using RevitLookup.Desktop.Geometry;
using RevitLookup.Desktop.Tests;
using RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;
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
    public async Task Open_HomePage_ShowsNameOfProduct()
    {
        // Act
        using var gallery = GalleryWindow.Open();

        // Assert
        var titles = gallery.Window.GetVisualDescendants().OfType<TextBlock>().Where(static text => text.Text is "RevitLookup UI");
        using (Assert.Multiple())
        {
            await Assert.That(gallery.Window.Title).IsEqualTo("RevitLookup UI");
            await Assert.That(titles.Count()).IsEqualTo(2).Because("the title bar and the home page show the name");
        }
    }

    [Test]
    public async Task Open_EachControlPage_ShowsWidthSliderOnlyForGeometry()
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var items = gallery.Menu.MenuItems.Single(static item => item.Header is "Project controls").Children;

        foreach (var item in items)
        {
            // Act
            var page = await gallery.OpenAsync(item);

            // Assert
            var hasSlider = page.GetVisualDescendants().OfType<OptionSlider>().Any(static slider => slider.Header is "Width");
            await Assert.That(hasSlider).IsEqualTo(page is GeometryPreviewPage).Because($"{item.Header} takes the available width");
        }
    }

    [Test]
    public async Task Open_GeometryPreviewPage_ShowsWidthOfSliderInXaml()
    {
        // Arrange
        using var gallery = GalleryWindow.Open();

        // Act
        var page = await gallery.OpenAsync<GeometryPreviewPage>();
        var slider = page.GetVisualDescendants().OfType<OptionSlider>().Single(static slider => slider.Header is "Width");

        // Assert
        await Assert.That(slider.FindAncestorOfType<ControlExample>()!.XamlCode).Contains($"Width=\"{slider.Value}\"").Because("the slider starts with a multiple of its step");
    }

    [Test]
    public async Task Open_NarrowestWindow_HasSpaceForLargestPicture()
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        gallery.Window.Width = gallery.Window.MinWidth;

        // Act
        var page = await gallery.OpenAsync<GeometryPreviewPage>();
        var preview = page.GetVisualDescendants().OfType<GeometryPreview>().First();
        var example = preview.FindAncestorOfType<ControlExample>()!;

        // Assert
        var place = new Rect(preview.Bounds.Size).TransformToAABB(preview.TransformToVisual(example)!.Value);
        await Assert.That(preview.Bounds.Width).IsEqualTo(GeometryPreviewPageViewModel.MaximumWidth);
        await Assert.That(new Rect(example.Bounds.Size).Contains(place)).IsTrue().Because($"{place} is inside {example.Bounds.Size}");
    }

    [Test]
    public async Task Value_EachWidth_PreservesPositionOfSlider()
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var page = await gallery.OpenAsync<GeometryPreviewPage>();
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
