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
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Markdown;
using LookupFoundation.UI.Avalonia.Playground.Appearance;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Desktop.About;
using RevitLookup.Desktop.About.Software;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Gallery.Emulators;
using RevitLookup.Playground.Gallery.ViewModels.Pages.Windows;
using RevitLookup.Playground.Gallery.Views.Pages.Windows;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Gallery.Tests.Pages;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class WindowPageTests
{
    [Test]
    public async Task MemberDelay_OpenWindow_SlowsOnlyWindow()
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var viewModel = (MainWindowPageViewModel)(await gallery.OpenAsync<MainWindowPage>()).DataContext!;

        // Act
        viewModel.MemberDelay = 200;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(gallery.Services.GetRequiredService<EmulatedWindow>().MemberDelay.Maximum).IsEqualTo(TimeSpan.FromMilliseconds(200));
            await Assert.That(gallery.Services.GetRequiredService<EmulatedDesktop>().MemberDelay.Maximum).IsEqualTo(TimeSpan.Zero);
        }
    }

    [Test]
    public async Task ShowSection_EachSection_ShowsItInOneWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        using var windows = new OpenWindows();
        var viewModel = (MainWindowPageViewModel)(await gallery.OpenAsync<MainWindowPage>()).DataContext!;

        foreach (var section in MainWindowPageViewModel.Sections)
        {
            // Act
            viewModel.Section = section;
            await viewModel.ShowSectionCommand.ExecuteAsync(null);
            await GalleryWindow.WaitAsync(() => windows.Items is [{ IsVisible: true }], cancellationToken);

            // Assert
            await Assert.That(((MainViewModel)windows.Items[0].DataContext!).Section).IsEqualTo(section);
        }
    }

    [Test]
    public async Task ShowSection_About_ShowsReleases(CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        using var windows = new OpenWindows();
        var viewModel = (MainWindowPageViewModel)(await gallery.OpenAsync<MainWindowPage>()).DataContext!;
        viewModel.Section = Section.About;

        // Act
        await viewModel.ShowSectionCommand.ExecuteAsync(null);

        // Assert
        await GalleryWindow.WaitAsync(() => windows.Items is [var window] && window.GetVisualDescendants().OfType<MarkdownView>().Any(), cancellationToken);
    }

    [Test]
    public async Task ShowElements_AnotherVersion_ReplacesWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        using var windows = new OpenWindows();
        var viewModel = (MainWindowPageViewModel)(await gallery.OpenAsync<MainWindowPage>()).DataContext!;
        await viewModel.ShowSectionCommand.ExecuteAsync(null);
        await GalleryWindow.WaitAsync(() => windows.Items.Count == 1, cancellationToken);
        var previousWindow = windows.Items[0];

        // Act
        viewModel.RevitVersion = 2021;
        await viewModel.ShowElementsCommand.ExecuteAsync(null);
        await GalleryWindow.WaitAsync(() => windows.Items.Count == 2, cancellationToken);
        var window = (MainViewModel)windows.Items[1].DataContext!;
        await GalleryWindow.WaitAsync(() => window.Explorer!.ObjectIds.Count == 1, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(previousWindow.IsVisible).IsFalse();
            await Assert.That(((AboutViewModel)window.GetSection(Section.About)).RevitVersion).StartsWith("2021");
            await Assert.That(window.Section).IsEqualTo(Section.Model);
        }
    }

    [Test]
    public async Task SetThemeVariant_OpenWindow_ChangesThemeOfWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open(ThemeVariant.Dark);
        using var windows = new OpenWindows();
        var viewModel = (MainWindowPageViewModel)(await gallery.OpenAsync<MainWindowPage>()).DataContext!;
        await viewModel.ShowSectionCommand.ExecuteAsync(null);
        await GalleryWindow.WaitAsync(() => windows.Items.Count == 1, cancellationToken);
        var firstTheme = windows.Items[0].ActualThemeVariant;

        // Act
        gallery.Services.GetRequiredService<IAppearanceService>().SetThemeVariant(ThemeVariant.Light);
        GalleryWindow.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(firstTheme).IsEqualTo(ThemeVariant.Dark);
            await Assert.That(windows.Items[0].ActualThemeVariant).IsEqualTo(ThemeVariant.Light);
            await Assert.That(gallery.Window.ActualThemeVariant).IsEqualTo(ThemeVariant.Light);
        }
    }

    [Test]
    [Arguments(1, "Delete Wall ")]
    [Arguments(1_500, "Delete 1,500 elements?")]
    public async Task Show_DeletionDialog_AsksAboutElements(int elementCount, string expectedTitle, CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var viewModel = (DeletionDialogPageViewModel)(await gallery.OpenAsync<DeletionDialogPage>()).DataContext!;
        viewModel.ElementCount = elementCount;

        // Act
        viewModel.ShowCommand.Execute(null);
        await GalleryWindow.WaitAsync(() => FindDialog(gallery) is not null, cancellationToken);
        var title = FindDialog(gallery)!.Title as string;
        FindDialog(gallery)!.GetVisualDescendants().OfType<Button>().Single(static button => button.Content is "Delete").Command?.Execute(null);

        // Assert
        await Assert.That(title).StartsWith(expectedTitle);
    }

    [Test]
    public async Task Show_SoftwareList_ShowsLibraries(CancellationToken cancellationToken)
    {
        // Arrange
        using var gallery = GalleryWindow.Open();
        var viewModel = (SoftwareListPageViewModel)(await gallery.OpenAsync<SoftwareListPage>()).DataContext!;

        // Act
        viewModel.ShowCommand.Execute(null);
        await GalleryWindow.WaitAsync(() => FindDialog(gallery) is not null, cancellationToken);

        // Assert
        await Assert.That(FindDialog(gallery)!.GetVisualDescendants().OfType<SoftwareListView>()).HasSingleItem();
    }

    private static ContentDialog? FindDialog(GalleryWindow gallery)
    {
        return gallery.Window.GetVisualDescendants().OfType<ContentDialog>().FirstOrDefault();
    }

    /// <summary>
    ///     Collects the windows of RevitLookup in the order of their opening.
    /// </summary>
    private sealed class OpenWindows : IDisposable
    {
        private readonly IDisposable _openHandler;
        private readonly List<MainWindow> _items = [];

        public OpenWindows()
        {
            _openHandler = Window.WindowOpenedEvent.AddClassHandler<MainWindow>((window, _) => _items.Add(window));
        }

        public IReadOnlyList<MainWindow> Items => _items;

        public void Dispose()
        {
            _openHandler.Dispose();
        }
    }
}
