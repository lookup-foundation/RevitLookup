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

using Autodesk.Revit.DB.Mechanical;
using Bogus;
using RevitLookup.Playground.Revit.Model.Building;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Represents a type of the elements in a category.
/// </summary>
/// <param name="document">The document that contains the type.</param>
/// <param name="category">The category of the type.</param>
/// <param name="index">The index of the type in the category.</param>
/// <param name="id">The ID of the type.</param>
/// <param name="name">The name of the type.</param>
internal sealed class SampleElementType(SampleDocument document, SampleCategory category, int index, long id, string name) : SampleElement(document, category, index, id, name)
{
    /// <inheritdoc />
    public override LevelLayout? Level => null;

    /// <inheritdoc />
    protected override SampleElement? OriginalType => null;

    /// <inheritdoc />
    public override string? OriginalMark => null;

    /// <inheritdoc />
    public override Randomizer CreateRandom(string memberName)
    {
        return Document.CreateRandom($"{Category.Name}/type {Index}/{memberName}");
    }

    /// <inheritdoc />
    public override IEnumerable<SampleElement> GetDependents()
    {
        return Document.GetElements(Category.Name).Where(element => Category.GetTypeIndex(element.Index) == Index);
    }

    /// <inheritdoc />
    protected override Element CreateObject()
    {
        return Category.Identifier switch
        {
            BuiltInCategory.OST_Walls => new WallType(this),
            BuiltInCategory.OST_Floors => new FloorType(this),
            BuiltInCategory.OST_DuctCurves => new DuctType(this),
            BuiltInCategory.OST_CurtainWallPanels => new PanelType(this),
            _ => new FamilySymbol(this)
        };
    }
}
