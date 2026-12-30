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

using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Desktop.Sections;

namespace RevitLookup.Desktop.Settings;

/// <summary>
///     Represents the section Settings.
/// </summary>
internal sealed partial class SettingsViewModel : SectionViewModel
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="SettingsViewModel" /> class.
    /// </summary>
    /// <param name="pages">The pages in the order of the list.</param>
    public SettingsViewModel(IEnumerable<SettingsPageViewModel> pages) : base(Section.Settings)
    {
        Pages = [.. pages];
        SelectedPage = Pages[0];
    }

    /// <summary>
    ///     Gets the pages of the settings.
    /// </summary>
    public IReadOnlyList<SettingsPageViewModel> Pages { get; }

    /// <summary>
    ///     Gets or sets the open page.
    /// </summary>
    /// <remarks>A list without a selected item sends <see langword="null" />, and the page is unchanged.</remarks>
    [AllowNull]
    public SettingsPageViewModel SelectedPage
    {
        get;
        set
        {
            var parent = Pages.FirstOrDefault(page => page.Children.Contains(value));
            var previousPage = field;

            field = value ?? field;
            Path = parent is null ? [field] : [parent, field];

            // A person who hides the pages below a page opens this page
            if (!field.Children.Contains(previousPage))
            {
                (parent ?? field).IsExpanded = true;
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(Path));
        }
    }

    /// <summary>
    ///     Gets the pages from the top level of the list to the open page.
    /// </summary>
    public IReadOnlyList<SettingsPageViewModel> Path { get; private set; } = [];

    /// <inheritdoc />
    public override void CopyFrom(SectionViewModel source)
    {
        var openPage = ((SettingsViewModel)source).SelectedPage;
        SelectedPage = Pages.Concat(Pages.SelectMany(static page => page.Children)).Single(page => page.Name == openPage.Name);
    }

    /// <inheritdoc />
    public override void OnWindowClosed()
    {
        foreach (var page in Pages)
        {
            page.OnWindowClosed();
        }
    }

    [RelayCommand]
    private void OpenPage(SettingsPageViewModel page)
    {
        SelectedPage = page;
    }
}
