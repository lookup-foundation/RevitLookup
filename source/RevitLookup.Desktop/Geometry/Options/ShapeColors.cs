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
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Contracts.Geometry;

namespace RevitLookup.Desktop.Geometry.Options;

/// <summary>
///     Represents one kind of geometry with the colors for a light or a dark background.
/// </summary>
internal sealed partial class ShapeColors : ObservableObject
{
    private readonly ColorSet _colorSet;
    private readonly ShapeDefinition _definition;
    private readonly ShapeOptions _shape;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ShapeColors" /> class.
    /// </summary>
    /// <param name="definition">The kind with its defaults.</param>
    /// <param name="shape">The kind with the values that both sets have in common.</param>
    /// <param name="colorSet">The set with the colors.</param>
    public ShapeColors(ShapeDefinition definition, ShapeOptions shape, ColorSet colorSet)
    {
        _definition = definition;
        _shape = shape;
        _colorSet = colorSet;
        Style = definition.CreateStyle(shape.Settings, colorSet);
        Parts = definition.Parts.Select(part => new PartOption(part, shape, colorSet)).ToArray();
    }

    /// <summary>
    ///     Gets the parts with their colors in the set.
    /// </summary>
    public IReadOnlyList<PartOption> Parts { get; }

    /// <summary>
    ///     Gets the current style for Revit and for the previews.
    /// </summary>
    [ObservableProperty]
    public partial ShapeStyle Style { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether a color of the set or a value that both sets have in common differs from its default.
    /// </summary>
    public bool HasChanges => Parts.Any(static part => part.HasChanges) || _shape.Sizes.Any(static size => size.HasChanges);

    /// <summary>
    ///     Reads the settings after a change.
    /// </summary>
    /// <remarks>A change of the colors in the other set preserves <see cref="Style" />.</remarks>
    public void Refresh()
    {
        var style = _definition.CreateStyle(_shape.Settings, _colorSet);

        // The equality of a record compares the reference of a list
        if (style with { Parts = Style.Parts } != Style || !style.Parts!.SequenceEqual(Style.Parts!))
        {
            Style = style;
        }

        foreach (var part in Parts)
        {
            part.Refresh();
        }

        ResetCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    ///     Returns the colors of the set and the values that both sets have in common to their defaults.
    /// </summary>
    [RelayCommand(CanExecute = nameof(HasChanges))]
    private void Reset()
    {
        _shape.Update(settings => settings.Reset(_colorSet));
    }
}
