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

namespace RevitLookup.Desktop.Geometry.Styles;

/// <summary>
///     Represents the preview, the parts with their colors, and the sizes of one kind of geometry.
/// </summary>
internal sealed class ShapeKindStyleViewModel : ObservableObject
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ShapeKindStyleViewModel" /> class.
    /// </summary>
    /// <param name="kindStyle">The kind.</param>
    /// <param name="choice">The choice of the colors, which has the same lifetime as the view model.</param>
    public ShapeKindStyleViewModel(ShapeKindStyle kindStyle, ColorSetChoice choice)
    {
        KindStyle = kindStyle;
        Choice = choice;

        choice.PropertyChanged += (_, _) => OnPropertyChanged(string.Empty);
    }

    /// <summary>
    ///     Gets the kind with the values that both sets of colors have in common.
    /// </summary>
    public ShapeKindStyle KindStyle { get; }

    /// <summary>
    ///     Gets the choice between the colors for a light and for a dark background.
    /// </summary>
    public ColorSetChoice Choice { get; }

    /// <summary>
    ///     Gets the parts and the style with the selected colors.
    /// </summary>
    public ShapeColors Colors => KindStyle.GetColors(Choice.Set);

    /// <summary>
    ///     Gets the parts and the style with the colors before a choice.
    /// </summary>
    public ShapeColors DefaultColors => KindStyle.GetColors(Choice.DefaultSet);
}
