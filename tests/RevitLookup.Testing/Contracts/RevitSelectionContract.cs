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

using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Selection;

namespace RevitLookup.Testing.Contracts;

/// <summary>
///     Defines the tests that each implementation of <see cref="IRevitSelection{TDocument}" /> passes.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
internal abstract class RevitSelectionContract<TDocument> : RevitContract where TDocument : class
{
    /// <summary>
    ///     Gets the tested selection.
    /// </summary>
    protected abstract IRevitSelection<TDocument> Selection { get; }

    /// <summary>
    ///     Gets an element of the active document with a place in the model, and its type.
    /// </summary>
    protected abstract (InspectedSource<TDocument> Element, InspectedSource<TDocument> Type) Sources { get; }

    /// <summary>
    ///     Gets a part of the geometry of the element, or <see langword="null" /> if the version of Revit selects only elements.
    /// </summary>
    protected abstract InspectedSource<TDocument>? Geometry { get; }

    /// <summary>
    ///     Gets an element of a document that the active one links, or <see langword="null" /> if the version of Revit doesn't select it.
    /// </summary>
    protected abstract InspectedSource<TDocument>? LinkedElement { get; }

    [Test]
    public async Task FindObject_ReferenceToElement_ReturnsItWithItsPath()
    {
        // Act
        var (source, foundSource, withoutDocument) = Run(() =>
        {
            var references = Selection.FindReferences(Sources.Element)!;

            return (Sources.Element, Selection.FindObject(references.Document, references.References.Single())!, Selection.FindReferences(new InspectedSource<TDocument>(new object(), Document: null, "Object")));
        });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((foundSource.Value.GetType(), foundSource.Document, foundSource.Path)).IsEqualTo((source.Value.GetType(), source.Document, source.Path));
            await Assert.That(withoutDocument).IsNull();
        }
    }

    [Test]
    public async Task Select_SameElementTwice_RaisesOneEvent()
    {
        // Arrange
        var changes = new List<SelectedReferences<TDocument>>();
        Selection.Changed += (_, eventArgs) => changes.Add(eventArgs.Selection);

        // Act
        var (firstChangeCount, selectedObjects) = Run(() =>
        {
            var references = Selection.FindReferences(Sources.Element)!;
            Selection.Select(references);
            var changeCount = changes.Count;
            Selection.Select(references);
            var selection = Selection.GetSelection(Sources.Element.Document!)!;

            return (changeCount, selection.References.Select(reference => Selection.FindObject(selection.Document, reference)!.Path).ToArray());
        });

        // Assert
        await Assert.That(firstChangeCount).IsEqualTo(1).Because("the method raises the event before it returns");
        await Assert.That(selectedObjects).IsEquivalentTo([Sources.Element.Path]);
        await Assert.That(changes).Count().IsEqualTo(1);
    }

    [Test]
    public async Task GetReferences_ElementAndOtherObject_SelectsOnlyElement()
    {
        // Act
        var (path, otherReferences) = Run(() =>
        {
            var reference = Selection.GetReferences(Sources.Element.Value)!.Single();

            return (Selection.FindObject(Sources.Element.Document!, reference)!.Path, Selection.GetReferences(new object()));
        });

        // Assert
        await Assert.That(path).IsEqualTo(Sources.Element.Path);
        await Assert.That(otherReferences).IsNull();
    }

    [Test]
    public async Task GetReferences_Geometry_SelectsItWithPathOfReference()
    {
        // Arrange
        Skip.When(Geometry is null, "The version of Revit selects only elements.");

        // Act
        var source = Run(() => Selection.FindObject(Sources.Element.Document!, Selection.GetReferences(Geometry!.Value)!.Single())!);

        // Assert
        await Assert.That(source.Value.GetType()).IsEqualTo(Geometry!.Value.GetType());
        await Assert.That(source.Path).EndsWith(".GetGeometryObjectFromReference()");
    }

    [Test]
    public async Task FindReferences_ElementOfLink_ReturnsReferencesInDocumentWithLink()
    {
        // Arrange
        Skip.When(LinkedElement is null, "The version of Revit selects only elements of the document itself.");

        // Act
        var references = Run(() => Selection.FindReferences(LinkedElement!)!);

        // Assert
        await Assert.That(references.Document).IsEqualTo(Sources.Element.Document);
        await Assert.That(references.References).IsNotEmpty();
    }

    [Test]
    public async Task CanShow_ElementAndItsType_IsTrueOnlyForPlacedElement()
    {
        // Act
        var (element, type) = Run(() => (Selection.CanShow(Sources.Element), Selection.CanShow(Sources.Type)));

        // Assert
        await Assert.That(element).IsTrue();
        await Assert.That(type).IsFalse();
    }
}
