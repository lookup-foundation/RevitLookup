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
using LookupFoundation.UI.Avalonia.Markdown;
using LookupFoundation.UI.Avalonia.Playground.Markup;
using RevitLookup.Contracts.Updates.Releases;
using RevitLookup.Playground.GitHub.Releases;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the release whose notes a <see cref="MarkdownView" /> shows.
/// </summary>
internal sealed partial class ChangelogPageViewModel : ObservableObject
{
    /// <summary>
    ///     Gets the releases of the emulated GitHub.
    /// </summary>
    public static IReadOnlyList<GitHubRelease> Releases { get; } = ReleaseCatalog.CreateReleases(address: string.Empty, hasNewVersion: true);

    /// <summary>
    ///     Gets the XAML of the notes.
    /// </summary>
    public static string Xaml { get; } = XamlSnippet.WriteElement("markdown:MarkdownView", [("Markdown", "{Binding Notes}")]);

    /// <summary>
    ///     Gets or sets the release whose notes the page shows.
    /// </summary>
    [ObservableProperty]
    public partial GitHubRelease Release { get; set; } = Releases[0];
}
