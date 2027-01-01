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

using Bogus;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Views;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Represents an element that the project has without a place in the building, for example the sketch of a wall.
/// </summary>
public sealed class ProjectElement : SampleElement
{
    private const long FirstFamilyId = 3_001;
    private const long FirstViewportId = 60_000_000;
    private readonly Func<ProjectElement, Element> _createObject;

    private ProjectElement(SampleDocument document, int index, long id, string name, Func<ProjectElement, Element> createObject) : base(document, SampleCategory.Hidden, index, id, name)
    {
        _createObject = createObject;
    }

    /// <summary>
    ///     Gets the position and the size of the view on the sheet, or <see langword="null" /> if the element is not a viewport.
    /// </summary>
    public ViewportPlacement? Placement { get; private init; }

    /// <summary>
    ///     Returns a view on a sheet.
    /// </summary>
    /// <param name="placement">The position and the size of the view.</param>
    /// <param name="number">The position of the view in the sheet.</param>
    /// <returns>The viewport.</returns>
    public static ProjectElement GetViewport(ViewportPlacement placement, int number)
    {
        var id = FirstViewportId + placement.Sheet.Index * 100 + number;

        return placement.Sheet.Document.GetProjectElement(id, () => new ProjectElement(placement.Sheet.Document, number, id, placement.View.Name, static element => new Viewport(element)) { Placement = placement });
    }

    /// <summary>
    ///     Returns the family of a type.
    /// </summary>
    /// <param name="elementType">The type.</param>
    /// <returns>The family. The types of one family return the same one.</returns>
    public static ProjectElement GetFamily(SampleElement elementType)
    {
        var name = FamilyNames.Get(elementType.Category, elementType.Name);
        var familyIndex = elementType.Category.TypeNames.Select(typeName => FamilyNames.Get(elementType.Category, typeName)).Distinct().Index().First(family => family.Item == name).Index;

        var categoryIndex = SampleCategory.All.Index().First(item => item.Item == elementType.Category).Index;
        var id = FirstFamilyId + categoryIndex * 100 + familyIndex;

        return elementType.Document.GetProjectElement(id, () => new ProjectElement(elementType.Document, familyIndex, id, name, static element => new Family(element)));
    }

    /// <summary>
    ///     Returns the sketch of a wall or a floor.
    /// </summary>
    /// <param name="owner">The element with the sketch.</param>
    /// <returns>The sketch. Its ID follows the one of the element.</returns>
    public static ProjectElement GetSketch(SampleElement owner)
    {
        var id = owner.Id + 1;

        return owner.Document.GetProjectElement(id, () => new ProjectElement(owner.Document, index: 0, id, "Sketch", static element => new Element(element)));
    }

    /// <inheritdoc />
    public override Randomizer CreateRandom(string memberName)
    {
        return Document.CreateRandom($"{Id}/{memberName}");
    }

    /// <inheritdoc />
    protected override Element CreateObject()
    {
        return _createObject(this);
    }
}
