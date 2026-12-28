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
    [ObservableProperty]
    public partial SettingsPageViewModel SelectedPage { get; set; }

    /// <inheritdoc />
    public override void CopyFrom(SectionViewModel source)
    {
        var openPage = ((SettingsViewModel)source).SelectedPage;
        SelectedPage = Pages.Single(page => page.GetType() == openPage.GetType());
    }
}
