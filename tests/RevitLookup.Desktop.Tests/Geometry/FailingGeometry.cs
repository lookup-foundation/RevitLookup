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

using RevitLookup.Contracts.Geometry;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Tests.Geometry;

/// <summary>
///     Represents an add-in that rejects each shape before the window waits for the response.
/// </summary>
internal sealed class FailingGeometry : IGeometry
{
    /// <summary>
    ///     The message of each failed request.
    /// </summary>
    public const string Message = "The add-in could not draw the geometry";

    /// <inheritdoc />
    public event EventHandler<GeometryState>? Changed
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public Task<DrawShapeResult> DrawAsync(DrawShapeRequest request, CancellationToken cancellationToken)
    {
        return Task.FromException<DrawShapeResult>(CreateError());
    }

    /// <inheritdoc />
    public Task HideAsync(HideShapesRequest request, CancellationToken cancellationToken)
    {
        return Task.FromException(CreateError());
    }

    private static RemoteInvocationException CreateError()
    {
        return new RemoteInvocationException(Message, errorCode: 0, errorData: null);
    }
}
