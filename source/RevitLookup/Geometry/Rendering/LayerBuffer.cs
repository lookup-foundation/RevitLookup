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
using RevitLookup.Geometry.Shapes;

namespace RevitLookup.Geometry.Rendering;

/// <summary>
///     Represents a layer of a shape in the memory of the graphics card.
/// </summary>
/// <param name="layer">The layer.</param>
/// <remarks>Revit permits the creation of the buffers only during the drawing of a view.</remarks>
internal sealed class LayerBuffer(ShapeLayer layer) : IDisposable
{
    private EffectInstance? _effect;
    private IndexBuffer? _indexBuffer;
    private int _indexCount;
    private bool _isEffectOutdated = true;
    private LayerLook _look;
    private int _primitiveCount;
    private VertexBuffer? _vertexBuffer;
    private int _vertexCount;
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

        if (_vertexBuffer?.IsValid() is not true || _indexBuffer?.IsValid() is not true || _vertexFormat?.IsValid() is not true)
        {
            CreateBuffers(layer.CreateGeometry());
        }

        if (_primitiveCount == 0)
        {
            return;
        }

        if (_isEffectOutdated || _effect?.IsValid() is not true)
        {
            UpdateEffect();
        }

        DrawContext.FlushBuffer(_vertexBuffer, _vertexCount, _indexBuffer, _indexCount, _vertexFormat, _effect, layer.IsSurface ? PrimitiveType.TriangleList : PrimitiveType.LineList, 0, _primitiveCount);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        DisposeBuffers();
        _effect?.Dispose();
        _effect = null;
    }

    private void CreateBuffers(LayerGeometry geometry)
    {
        DisposeBuffers();

        _primitiveCount = geometry.Indices.Length / (layer.IsSurface ? 3 : 2);
        if (_primitiveCount == 0)
        {
            return;
        }

        CreateVertexBuffer(geometry.Vertices);
        CreateIndexBuffer(geometry.Indices);
        _vertexFormat = new VertexFormat(VertexFormatBits.Position);
    }

    private void CreateVertexBuffer(ModelVector[] vertices)
    {
        var size = vertices.Length * VertexPosition.GetSizeInFloats();
        _vertexCount = vertices.Length;
        _vertexBuffer = new VertexBuffer(size);
        _vertexBuffer.Map(size);

        var stream = _vertexBuffer.GetVertexStreamPosition();
        foreach (var vertex in vertices)
        {
            stream.AddVertex(new VertexPosition(new XYZ(vertex.X, vertex.Y, vertex.Z)));
        }

        _vertexBuffer.Unmap();
    }

    private void CreateIndexBuffer(int[] indices)
    {
        _indexCount = _primitiveCount * (layer.IsSurface ? IndexTriangle.GetSizeInShortInts() : IndexLine.GetSizeInShortInts());
        _indexBuffer = new IndexBuffer(_indexCount);
        _indexBuffer.Map(_indexCount);

        if (layer.IsSurface)
        {
            var stream = _indexBuffer.GetIndexStreamTriangle();
            for (var i = 0; i < indices.Length; i += 3)
            {
                stream.AddTriangle(new IndexTriangle(indices[i], indices[i + 1], indices[i + 2]));
            }
        }
        else
        {
            var stream = _indexBuffer.GetIndexStreamLine();
            for (var i = 0; i < indices.Length; i += 2)
            {
                stream.AddLine(new IndexLine(indices[i], indices[i + 1]));
            }
        }

        _indexBuffer.Unmap();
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
        _vertexBuffer?.Dispose();
        _vertexBuffer = null;
        _indexBuffer?.Dispose();
        _indexBuffer = null;
        _vertexFormat?.Dispose();
        _vertexFormat = null;
    }
}
