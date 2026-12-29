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

using CommunityToolkit.Mvvm.ComponentModel;
using LookupFoundation.UI.Avalonia.Playground.Markup;
using RevitLookup.Contracts.Updates;
using RevitLookup.Contracts.Updates.Releases;
using RevitLookup.Desktop.About.Releases;
using RevitLookup.Playground.GitHub.Releases;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the options of <see cref="ReleaseNotesView" />.
/// </summary>
internal sealed partial class ReleaseNotesPageViewModel : ObservableObject
{
    /// <summary>
    ///     Gets the releases of the emulated GitHub.
    /// </summary>
    public static IReadOnlyList<GitHubRelease> Releases { get; } = ReleaseCatalog.CreateReleases(address: string.Empty, hasNewVersion: true);

    /// <summary>
    ///     Gets or sets the release whose notes the page shows.
    /// </summary>
    [ObservableProperty]
    public partial GitHubRelease Release { get; set; } = Releases[0];

    /// <summary>
    ///     Gets or sets the text of the notes in the Markdown format.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Notes))]
    public partial string Markdown { get; set; } = Releases[0].Body ?? string.Empty;

    /// <summary>
    ///     Gets or sets the width of the notes.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Xaml))]
    public partial double Width { get; set; } = ExampleWidth.Available;

    /// <summary>
    ///     Gets a list with the release.
    /// </summary>
    /// <remarks>The view reads the text of its release once, and a changed text creates another view.</remarks>
    public IReadOnlyList<Release> Notes => [new(new UpdateRelease { Name = Release.TagName, Notes = Markdown, PublishedAt = Release.PublishedAt, PageUrl = Release.HtmlUrl })];

    /// <summary>
    ///     Gets the XAML of the notes with the selected options.
    /// </summary>
    public string Xaml => XamlSnippet.WriteElement("releases:ReleaseNotesView", [("Width", $"{Width}"), ("DataContext", "{Binding Release}")]);

    partial void OnReleaseChanged(GitHubRelease value)
    {
        Markdown = value.Body ?? string.Empty;
    }
}
