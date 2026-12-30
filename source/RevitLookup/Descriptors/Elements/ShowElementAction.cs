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

using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitLookup.Descriptors.Actions;

namespace RevitLookup.Descriptors.Elements;

/// <summary>
///     Selects an element and zooms a view of its document to it.
/// </summary>
internal sealed class ShowElementAction : DescriptorAction<Element, Document>
{
    /// <inheritdoc />
    public override string Id => "show";

    /// <inheritdoc />
    public override string Name => "Zoom to Selection";

    /// <inheritdoc />
    public override string Shortcut => "F7";

    /// <summary>
    ///     Checks whether a view can contain an object.
    /// </summary>
    /// <param name="value">The object of a document.</param>
    /// <returns><see langword="false" /> for a type and a family; otherwise, <see langword="true" />.</returns>
    public static bool CanBeInView(object value)
    {
        return value is not (ElementType or Family);
    }

    /// <inheritdoc />
    protected override bool CanExecute(Element element, Document? document)
    {
        return element is { IsValidObject: true, Document.IsLinked: false } && CanBeInView(element);
    }

    /// <inheritdoc />
    protected override IReadOnlyList<object> Execute(Element element, Document? document)
    {
        using var uiDocument = new UIDocument(element.Document);
        uiDocument.ShowElements(element);
        uiDocument.Selection.SetElementIds([element.Id]);

        return [];
    }
}
