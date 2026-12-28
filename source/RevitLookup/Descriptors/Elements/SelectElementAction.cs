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
///     Selects an element in the window of its document.
/// </summary>
internal sealed class SelectElementAction : DescriptorAction<Element, Document>
{
    /// <inheritdoc />
    public override string Id => "select";

    /// <inheritdoc />
    public override string Name => "Select in Revit";

    /// <inheritdoc />
    public override string Shortcut => "F6";

    /// <inheritdoc />
    protected override bool CanExecute(Element element, Document? document)
    {
        return element is { IsValidObject: true, Document.IsLinked: false };
    }

    /// <inheritdoc />
    protected override IReadOnlyList<object> Execute(Element element, Document? document)
    {
        using var uiDocument = new UIDocument(element.Document);
        uiDocument.Selection.SetElementIds([element.Id]);

        return [];
    }
}
