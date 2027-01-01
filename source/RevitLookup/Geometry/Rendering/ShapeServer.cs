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
using Autodesk.Revit.DB.ExternalService;
using RevitLookup.Backend.Geometry;
using RevitLookup.Backend.Geometry.Shapes;

namespace RevitLookup.Geometry.Rendering;

/// <summary>
///     Represents a shape that Revit draws in the views of one document.
/// </summary>
/// <remarks>
///     Revit can call <see cref="RenderScene" /> on another thread than the other methods, therefore a lock protects the layers.
///     The drawing reads only a copy of the geometry and never the model.
/// </remarks>
internal sealed class ShapeServer : IDirectContext3DServer, IViewShape
{
    private readonly Document _document;
    private readonly Guid _id = Guid.NewGuid();
    private readonly Lock _lock = new();

    private LayerBuffer[] _buffers = [];
    private ShapeDrawing _drawing;
    private bool _isHidden;

    private ShapeServer(Document document, ShapeDrawing drawing)
    {
        _document = document;
        _drawing = drawing;
    }

    /// <inheritdoc />
    public event EventHandler<ShapeFailedEventArgs>? Failed;

    /// <summary>
    ///     Adds a shape to the views of a document.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="drawing">The layers of the shape.</param>
    /// <param name="styles">The color of each layer.</param>
    /// <returns>The shape.</returns>
    public static ShapeServer Register(Document document, ShapeDrawing drawing, IReadOnlyList<LayerStyle> styles)
    {
        var server = new ShapeServer(document, drawing);
        server.Update(drawing, styles);

        var service = GetService();
        service.AddServer(server);
        service.SetActiveServers([..service.GetActiveServerIds(), server._id]);

        return server;
    }

    /// <inheritdoc />
    public void Update(ShapeDrawing drawing, IReadOnlyList<LayerStyle> styles)
    {
        lock (_lock)
        {
            if (drawing != _drawing || _buffers.Length == 0)
            {
                DisposeBuffers();
                _drawing = drawing;
                _buffers = drawing.Layers.Select(static layer => new LayerBuffer(layer)).ToArray();
            }

            for (var i = 0; i < _buffers.Length; i++)
            {
                _buffers[i].Style = styles[i];
            }
        }
    }

    /// <inheritdoc />
    /// <remarks>The method releases the memory of the graphics card and removes the server from Revit.</remarks>
    public void Dispose()
    {
        lock (_lock)
        {
            _isHidden = true;
            DisposeBuffers();
        }

        try
        {
            GetService().RemoveServer(_id);
        }
        catch (Autodesk.Revit.Exceptions.ArgumentException)
        {
            // Revit can refuse to remove a server that an open document used
        }
    }

    /// <inheritdoc />
    /// <remarks>An exception in the callback hides the shape, because Revit would call the same code for each frame.</remarks>
    public void RenderScene(View view, DisplayStyle displayStyle)
    {
        Exception failure;

        lock (_lock)
        {
            if (_isHidden)
            {
                return;
            }

            try
            {
                foreach (var buffer in _buffers)
                {
                    buffer.Draw();
                }

                return;
            }
            catch (Exception exception)
            {
                _isHidden = true;
                failure = exception;
            }
        }

        Failed?.Invoke(this, new ShapeFailedEventArgs(failure));
    }

    /// <inheritdoc />
    public bool CanExecute(View view)
    {
        lock (_lock)
        {
            return !_isHidden && _document.IsValidObject && view.Document.Equals(_document);
        }
    }

    /// <inheritdoc />
    public bool UseInTransparentPass(View view)
    {
        lock (_lock)
        {
            return Array.Exists(_buffers, static buffer => buffer.IsTransparent);
        }
    }

    /// <inheritdoc />
    /// <remarks>Revit reads the box to fit the view to its content.</remarks>
    public Outline GetBoundingBox(View view)
    {
        lock (_lock)
        {
            return new Outline(new XYZ(_drawing.Min.X, _drawing.Min.Y, _drawing.Min.Z), new XYZ(_drawing.Max.X, _drawing.Max.Y, _drawing.Max.Z));
        }
    }

    /// <inheritdoc />
    public Guid GetServerId()
    {
        return _id;
    }

    /// <inheritdoc />
    public ExternalServiceId GetServiceId()
    {
        return ExternalServices.BuiltInExternalServices.DirectContext3DService;
    }

    /// <inheritdoc />
    public string GetName()
    {
        return "RevitLookup shape";
    }

    /// <inheritdoc />
    public string GetDescription()
    {
        return "Draws the geometry that a person selects in RevitLookup";
    }

    /// <inheritdoc />
    public string GetVendorId()
    {
        return "RevitLookup";
    }

    /// <inheritdoc />
    public string GetApplicationId()
    {
        return string.Empty;
    }

    /// <inheritdoc />
    public string GetSourceId()
    {
        return string.Empty;
    }

    /// <inheritdoc />
    public bool UsesHandles()
    {
        return false;
    }

    private static MultiServerService GetService()
    {
        return (MultiServerService)ExternalServiceRegistry.GetService(ExternalServices.BuiltInExternalServices.DirectContext3DService);
    }

    private void DisposeBuffers()
    {
        foreach (var buffer in _buffers)
        {
            buffer.Dispose();
        }

        _buffers = [];
    }
}
