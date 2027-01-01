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
using RevitLookup.Desktop.Geometry.Styles.Definitions;

namespace RevitLookup.Desktop.Geometry.Styles;

/// <summary>
///     Represents the choice of a person between the colors for a light and for a dark background.
/// </summary>
/// <param name="colorSet">The set before a choice.</param>
internal sealed partial class ColorSetChoice(ColorSet colorSet) : ObservableObject
{
    /// <summary>
    ///     Gets the set before a choice.
    /// </summary>
    [ObservableProperty]
    public partial ColorSet DefaultSet { get; private set; } = colorSet;

    /// <summary>
    ///     Gets the selected set.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Index))]
    public partial ColorSet Set { get; private set; } = colorSet;

    /// <summary>
    ///     Gets or sets the index of the selected set in the order light, dark.
    /// </summary>
    /// <remarks>A control without a selected item sends -1, and the choice is unchanged.</remarks>
    public int Index
    {
        get => Set == ColorSet.Light ? 0 : 1;
        set => Set = value < 0 ? Set : ColorSet.All[value];
    }

    /// <summary>
    ///     Selects the default set.
    /// </summary>
    public void Reset()
    {
        Set = DefaultSet;
    }

    /// <summary>
    ///     Replaces the default set. Another set also replaces the choice.
    /// </summary>
    /// <param name="defaultSet">The set that the choice follows, for example the one for the theme of the window.</param>
    public void Follow(ColorSet defaultSet)
    {
        if (DefaultSet != defaultSet)
        {
            DefaultSet = defaultSet;
            Reset();
        }
    }
}
