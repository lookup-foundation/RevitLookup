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

using Autodesk.Revit.DB.DirectContext3D;
using RevitLookup.Backend.Geometry.Shapes;

namespace RevitLookup.Geometry.Rendering;

/// <summary>
///     Represents a layer of a shape in the memory of the graphics card.
/// </summary>
/// <param name="layer">The layer.</param>
/// <remarks>Revit permits the creation of the buffers only during the drawing of a view.</remarks>
internal sealed class LayerBuffer(ShapeLayer layer) : IDisposable
{
    private readonly List<PrimitiveBuffer> _buffers = [];
    private EffectInstance? _effect;
    private bool _isEffectOutdated = true;
    private LayerLook _look;
    private VertexFormat? _vertexFormat;

    /// <summary>
    ///     Gets the layer.
    /// </summary>
    public ShapeLayer Layer => layer;

    /// <summary>
    ///     Gets or sets the color of the layer.
    /// </summary>
    public LayerLook Look
    {
        get => _look;
        set
        {
            _isEffectOutdated |= value != _look;
            _look = value;
        }
    }

    /// <summary>
    ///     Gets a value indicating whether Revit draws the layer after the opaque objects of the model.
    /// </summary>
    public bool IsTransparent => Look is { IsVisible: true, Transparency: > 0 };

    /// <summary>
    ///     Draws the layer in the current view.
    /// </summary>
    /// <remarks>
    ///     Revit draws a view with transparent objects in two passes. A surface belongs to one of them, and the lines belong to both.
    ///     A change of the graphics state invalidates the buffers, for example a resize of the view. The method creates them again.
    /// </remarks>
    public void Draw()
    {
        if (!Look.IsVisible || (layer.IsSurface && DrawContext.IsTransparentPass() != IsTransparent))
        {
            return;
        }

        if (_vertexFormat?.IsValid() is not true || !_buffers.TrueForAll(static buffer => buffer.IsValid))
        {
            CreateBuffers();
        }

        if (_isEffectOutdated || _effect?.IsValid() is not true)
        {
            UpdateEffect();
        }

        foreach (var buffer in _buffers)
        {
            buffer.Draw(_vertexFormat!, _effect!);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        DisposeBuffers();
        _effect?.Dispose();
        _effect = null;
    }

    private void CreateBuffers()
    {
        DisposeBuffers();

        foreach (var geometry in layer.CreateGeometry().Split(layer.PrimitiveSize).Where(static geometry => geometry.Indices.Length > 0))
        {
            var buffer = new PrimitiveBuffer(layer.IsSurface);
            _buffers.Add(buffer);
            buffer.Write(geometry);
        }

        _vertexFormat = new VertexFormat(VertexFormatBits.Position);
    }

    private void UpdateEffect()
    {
        if (_effect?.IsValid() is not true)
        {
            _effect?.Dispose();
            _effect = new EffectInstance(VertexFormatBits.Position);
        }

        _effect.SetColor(new Color(Look.Red, Look.Green, Look.Blue));

        if (layer.IsSurface)
        {
            _effect.SetTransparency(Look.Transparency);
        }

        _isEffectOutdated = false;
    }

    private void DisposeBuffers()
    {
        _buffers.ForEach(static buffer => buffer.Dispose());
        _buffers.Clear();
        _vertexFormat?.Dispose();
        _vertexFormat = null;
    }
}
