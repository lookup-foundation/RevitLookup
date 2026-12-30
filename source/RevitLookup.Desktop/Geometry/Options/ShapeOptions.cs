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
using LookupFoundation.UI.Avalonia.Icons;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.Geometry.Options;

/// <summary>
///     Represents the look of one kind of geometry that a person changes on a page of the settings or beside a picture.
/// </summary>
internal sealed partial class ShapeOptions : ObservableObject
{
    private readonly ShapeDefinition _definition;
    private readonly SettingsFile<GeometrySettings> _file;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ShapeOptions" /> class.
    /// </summary>
    /// <param name="definition">The kind with its defaults.</param>
    /// <param name="file">The settings of all kinds.</param>
    public ShapeOptions(ShapeDefinition definition, SettingsFile<GeometrySettings> file)
    {
        _definition = definition;
        _file = file;
        Settings = definition.Read(file.Current);
        Style = definition.CreateStyle(Settings);
        Parts = definition.Parts.Select(part => new PartOption(part, this)).ToArray();
        Sizes = definition.Sizes.Select(size => new SizeOption(size, this)).ToArray();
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
    ///     Gets the parts.
    /// </summary>
    public IReadOnlyList<PartOption> Parts { get; }

    /// <summary>
    ///     Gets the transparency and the sizes.
    /// </summary>
    public IReadOnlyList<SizeOption> Sizes { get; }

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
    ///     Gets the current look for Revit and for <see cref="Preview" />.
    /// </summary>
    [ObservableProperty]
    public partial ShapeStyle Style { get; private set; }

    /// <summary>
    ///     Gets the geometry of the example with the current sizes.
    /// </summary>
    [ObservableProperty]
    public partial Geometry3D? Preview { get; private set; }

    /// <summary>
    ///     Changes the look.
    /// </summary>
    /// <param name="change">The function that creates the new settings of the kind from the previous ones.</param>
    public void Update(Func<ShapeSettings, ShapeSettings> change)
    {
        _file.Update(settings => _definition.Write(settings, change(_definition.Read(settings))));
    }

    /// <summary>
    ///     Reads the settings after a change.
    /// </summary>
    /// <returns><see langword="true" /> if the look of the kind changed; otherwise, <see langword="false" />.</returns>
    public bool Refresh()
    {
        var settings = _definition.Read(_file.Current);
        if (settings == Settings)
        {
            return false;
        }

        Settings = settings;
        Style = _definition.CreateStyle(settings);
        Preview = _definition.CreatePreview(settings);

        foreach (var part in Parts)
        {
            part.Refresh();
        }

        foreach (var size in Sizes)
        {
            size.Refresh();
        }

        return true;
    }

    /// <summary>
    ///     Returns the look to its defaults.
    /// </summary>
    [RelayCommand]
    public void Reset()
    {
        Update(static _ => new ShapeSettings());
    }
}
