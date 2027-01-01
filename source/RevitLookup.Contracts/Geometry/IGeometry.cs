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

using PolyType;
using StreamJsonRpc;

namespace RevitLookup.Contracts.Geometry;

/// <summary>
///     Defines a contract that draws shapes in the views of Revit.
/// </summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IGeometry
{
    /// <summary>
    ///     An event that is raised when a shape appears or disappears, and when its drawing fails.
    /// </summary>
    [JsonRpcEvent("geometry/changed")]
    event EventHandler<GeometryState>? Changed;

    /// <summary>
    ///     Draws the geometry of an object.
    /// </summary>
    /// <param name="request">The object and the style of its shape.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous draw operation.
    ///     The task result contains the identifier of the shape.
    /// </returns>
    /// <remarks>
    ///     If a view already contains the shape of the object, the shape receives the new style.
    ///     Another shape is visible in the views of its document until a request hides it, the document closes, or the connection ends.
    /// </remarks>
    [JsonRpcMethod("geometry/draw")]
    Task<DrawShapeResult> DrawAsync(DrawShapeRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Hides shapes.
    /// </summary>
    /// <param name="request">The identifiers of the shapes.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous hide operation.</returns>
    [JsonRpcMethod("geometry/hide")]
    Task HideAsync(HideShapesRequest request, CancellationToken cancellationToken);
}
