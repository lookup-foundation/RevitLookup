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

using RevitLookup.Backend.Inspection.Elements;

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Defines the tests that each implementation of <see cref="IRevitElements{TDocument}" /> passes.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
internal abstract class RevitElementsContract<TDocument> where TDocument : class
{
    private const long UnknownElementId = 999_999_999;

    /// <summary>
    ///     Gets the tested elements.
    /// </summary>
    protected abstract IRevitElements<TDocument> Elements { get; }

    /// <summary>
    ///     Gets an open document, whose active view shows a wall.
    /// </summary>
    protected abstract TDocument Document { get; }

    /// <summary>
    ///     Gets the ID and the unique ID of a wall with a type.
    /// </summary>
    protected abstract (long Id, string UniqueId) Wall { get; }

    [Test]
    public async Task ReadProperties_WallAndItsType_AreInListOfElements()
    {
        // Act
        var (ids, wall, wallType, unknownElement) = Run(() =>
        {
            var properties = Elements.ReadProperties(Document, Wall.Id)!;

            return (Elements.GetElementIds(Document), properties, Elements.ReadProperties(Document, properties.TypeId!.Value)!, Elements.ReadProperties(Document, UnknownElementId));
        });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(ids).Contains(wall.ElementId).And.Contains(wallType.ElementId).And.HasDistinctItems();
            await Assert.That((wall.ElementId, wall.IsType)).IsEqualTo((Wall.Id, false));
            await Assert.That(wallType.IsType).IsTrue();
            await Assert.That(Run(() => Elements.GetCategoryName(Document, wall.CategoryId!.Value))).IsEqualTo("Walls");
            await Assert.That(unknownElement).IsNull();
        }
    }

    [Test]
    public async Task GetElementIds_CategoryAndClass_ContainWallsWithoutTypes()
    {
        // Act
        var (ids, areTypes) = Run(() =>
        {
            var wall = Elements.ReadProperties(Document, Wall.Id)!;
            var foundIds = Elements.GetElementIds(Document, "Walls", wall.Class.Name);

            return (foundIds, foundIds.Select(id => Elements.ReadProperties(Document, id)!.IsType).Distinct().ToArray());
        });

        // Assert
        await Assert.That(ids).Contains(Wall.Id);
        await Assert.That(areTypes).IsEquivalentTo([false]);
    }

    [Test]
    public async Task GetElementIds_BaseClass_ContainElementsOfDerivedClass()
    {
        // Act
        var ids = Run(() => Elements.GetElementIds(Document, category: null, Elements.ReadProperties(Document, Wall.Id)!.Class.BaseType!.Name));

        // Assert
        await Assert.That(ids).Contains(Wall.Id);
    }

    [Test]
    public async Task GetElementName_ActiveView_StartsWithTypeOfView()
    {
        // Act
        var name = Run(() => Elements.GetElementName(Elements.GetActiveView(Document)!));

        // Assert
        await Assert.That(name).Contains(": ");
    }

    [Test]
    public async Task GetVisibleElementIds_ActiveView_ArePartOfDocument()
    {
        // Act
        var (isListed, visibleIds, ids) = Run(() =>
        {
            var viewId = Elements.GetElementId(Elements.GetActiveView(Document)!)!.Value;

            return (Elements.HasVisibleElements(Document, viewId), Elements.GetVisibleElementIds(Document, viewId), Elements.GetElementIds(Document));
        });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isListed).IsTrue();
            await Assert.That(visibleIds).Contains(Wall.Id);
            await Assert.That(visibleIds.Except(ids)).IsEmpty();
            await Assert.That(Run(() => Elements.HasVisibleElements(Document, Wall.Id))).IsFalse();
        }
    }

    [Test]
    public async Task FindElementId_UniqueId_ReturnsOnlyExistingElement()
    {
        // Act
        var (id, unknownId) = Run(() => (Elements.FindElementId(Document, Wall.UniqueId), Elements.FindElementId(Document, "Missing")));

        // Assert
        await Assert.That(id).IsEqualTo(Wall.Id);
        await Assert.That(unknownId).IsNull();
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
