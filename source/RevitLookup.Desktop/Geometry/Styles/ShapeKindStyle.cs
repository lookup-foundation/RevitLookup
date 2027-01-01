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
using LookupFoundation.UI.Avalonia.Icons;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Geometry.Styles.Definitions;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.Geometry.Styles;

/// <summary>
///     Represents one kind of geometry with the settings that a person changes on a page of the settings or beside a picture.
/// </summary>
internal sealed partial class ShapeKindStyle : ObservableObject
{
    private readonly ShapeColors _darkColors;
    private readonly ShapeDefinition _definition;
    private readonly SettingsFile<GeometrySettings> _file;
    private readonly ShapeColors _lightColors;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ShapeKindStyle" /> class.
    /// </summary>
    /// <param name="definition">The kind with its defaults.</param>
    /// <param name="file">The settings of all kinds.</param>
    public ShapeKindStyle(ShapeDefinition definition, SettingsFile<GeometrySettings> file)
    {
        _definition = definition;
        _file = file;
        Settings = definition.Read(file.Current);
        Sizes = definition.Sizes.Select(size => new SizeStyle(size, this)).ToArray();
        _lightColors = new ShapeColors(definition, this, ColorSet.Light);
        _darkColors = new ShapeColors(definition, this, ColorSet.Dark);
        Sample = definition.Sample.CreateGeometry();
        Preview = definition.CreatePreview(Settings);
        PreviewFrame = definition.CreatePreviewFrame();
    }

    /// <summary>
    ///     Gets the kind.
    /// </summary>
    public ShapeKind Kind => _definition.Kind;

    /// <summary>
    ///     Gets the name of the kind.
    /// </summary>
    public string Name => _definition.Name;

    /// <summary>
    ///     Gets the meaning of the kind.
    /// </summary>
    public string Description => _definition.Description;

    /// <summary>
    ///     Gets the icon of the kind.
    /// </summary>
    public Symbol Icon => _definition.Icon;

    /// <summary>
    ///     Gets the transparency and the sizes.
    /// </summary>
    public IReadOnlyList<SizeStyle> Sizes { get; }

    /// <summary>
    ///     Gets the geometry of an example.
    /// </summary>
    public Geometry3D? Sample { get; }

    /// <summary>
    ///     Gets the geometry of the example with the largest sizes, which specifies the scale of <see cref="Preview" />.
    /// </summary>
    public Geometry3D? PreviewFrame { get; }

    /// <summary>
    ///     Gets the changes of a person.
    /// </summary>
    public ShapeSettings Settings { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether a value of the kind differs from its default.
    /// </summary>
    public bool HasChanges => _lightColors.HasChanges || _darkColors.HasChanges;

    /// <summary>
    ///     Gets the geometry of the example with the current sizes.
    /// </summary>
    [ObservableProperty]
    public partial Geometry3D? Preview { get; private set; }

    /// <summary>
    ///     Gets the parts and the style with the colors of a set.
    /// </summary>
    /// <param name="colorSet">The set.</param>
    /// <returns>The parts and the style.</returns>
    public ShapeColors GetColors(ColorSet colorSet)
    {
        return colorSet == ColorSet.Light ? _lightColors : _darkColors;
    }

    /// <summary>
    ///     Changes the settings.
    /// </summary>
    /// <param name="change">The function that creates the new settings of the kind from the previous ones.</param>
    public void Update(Func<ShapeSettings, ShapeSettings> change)
    {
        _file.Update(settings => _definition.Write(settings, change(_definition.Read(settings))));
    }

    /// <summary>
    ///     Reads the settings after a change.
    /// </summary>
    /// <returns><see langword="true" /> if the settings of the kind changed; otherwise, <see langword="false" />.</returns>
    public bool Refresh()
    {
        var settings = _definition.Read(_file.Current);
        if (settings == Settings)
        {
            return false;
        }

        Settings = settings;
        Preview = _definition.CreatePreview(settings);

        foreach (var size in Sizes)
        {
            size.Refresh();
        }

        _lightColors.Refresh();
        _darkColors.Refresh();

        return true;
    }
}
