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

using RevitLookup.Backend.Geometry;
using RevitLookup.Backend.Geometry.Shapes;

namespace RevitLookup.Backend.Tests.Geometry;

/// <summary>
///     Defines the tests that each implementation of <see cref="IRevitViews{TDocument}" /> passes.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
internal abstract class RevitViewsContract<TDocument> where TDocument : class
{
    /// <summary>
    ///     Gets the tested views.
    /// </summary>
    protected abstract IRevitViews<TDocument> Views { get; }

    /// <summary>
    ///     Gets the active document and a document that it links.
    /// </summary>
    protected abstract (TDocument Active, TDocument Linked) Documents { get; }

    /// <summary>
    ///     Gets the number of the shapes in the views of the active document.
    /// </summary>
    protected abstract int ShapeCount { get; }

    [Test]
    public async Task FindViewDocument_ActiveAndLinkedDocument_ReturnsActiveOne()
    {
        // Act
        var (active, linked) = Run(() => (Views.FindViewDocument(Documents.Active), Views.FindViewDocument(Documents.Linked)));

        // Assert
        await Assert.That(active).IsSameReferenceAs(Documents.Active);
        await Assert.That(linked).IsSameReferenceAs(Documents.Active);
    }

    [Test]
    public async Task Add_DisposedShape_IsAbsentInViews()
    {
        // Act
        var (countBefore, countAfter) = Run(() =>
        {
            var shape = Views.Add(Documents.Active, new ShapeDrawing([], min: default, max: default), []);
            Views.Refresh(Documents.Active);
            var count = ShapeCount;
            shape.Dispose();
            Views.Refresh(Documents.Active);

            return (count, ShapeCount);
        });

        // Assert
        await Assert.That(countBefore).IsEqualTo(1);
        await Assert.That(countAfter).IsEqualTo(0);
    }

    /// <summary>
    ///     Calls the interface on the thread of the implementation.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="call">The function with the calls.</param>
    /// <returns>The result of the function.</returns>
    protected virtual TResult Run<TResult>(Func<TResult> call)
    {
        return call();
    }
}
