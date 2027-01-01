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

using CommunityToolkit.Mvvm.Input;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Geometry.Styles.Definitions;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.Geometry.Styles;

/// <summary>
///     Represents the styles of all kinds of geometry, which are the same in all windows.
/// </summary>
/// <remarks>The user interface thread reads and changes the styles.</remarks>
internal sealed partial class GeometryStyles
{
    private readonly SettingsFile<GeometrySettings> _file;

    /// <summary>
    ///     Initializes a new instance of the <see cref="GeometryStyles" /> class.
    /// </summary>
    /// <param name="file">The settings of all kinds.</param>
    public GeometryStyles(SettingsFile<GeometrySettings> file)
    {
        _file = file;
        Shapes = ShapeDefinition.All.Select(definition => new ShapeKindStyle(definition, file)).ToArray();
        file.Changed += OnFileChanged;
    }

    /// <summary>
    ///     An event that is raised after a change of a style.
    /// </summary>
    public event EventHandler? StylesChanged;

    /// <summary>
    ///     Gets the kinds in the order of the settings.
    /// </summary>
    public IReadOnlyList<ShapeKindStyle> Shapes { get; }

    private bool HasChanges => Shapes.Any(static shape => shape.HasChanges);

    /// <summary>
    ///     Finds the style of a kind.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The style, or <see langword="null" /> for a kind of a later version of Revit.</returns>
    public ShapeKindStyle? Find(ShapeKind kind)
    {
        return Shapes.FirstOrDefault(shape => shape.Kind == kind);
    }

    /// <summary>
    ///     Returns all kinds with both sets of colors to their defaults.
    /// </summary>
    [RelayCommand(CanExecute = nameof(HasChanges))]
    public void Reset()
    {
        _file.Update(static _ => new GeometrySettings());
    }

    private void OnFileChanged(object? sender, EventArgs eventArgs)
    {
        if (Shapes.Count(static shape => shape.Refresh()) > 0)
        {
            ResetCommand.NotifyCanExecuteChanged();
            StylesChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
