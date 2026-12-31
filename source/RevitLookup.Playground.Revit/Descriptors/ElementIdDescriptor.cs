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

using LookupEngine.Abstractions;

namespace RevitLookup.Playground.Revit.Descriptors;

/// <summary>
///     Describes an identifier and replaces it with its element or its category.
/// </summary>
internal sealed class ElementIdDescriptor : Descriptor, IDescriptorRedirector<Document>
{
    private readonly ElementId _elementId;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ElementIdDescriptor" /> class.
    /// </summary>
    /// <param name="elementId">The identifier.</param>
    public ElementIdDescriptor(ElementId elementId)
    {
        _elementId = elementId;
        Name = elementId.ToString();
    }

    /// <inheritdoc />
    /// <remarks>The identifier of the element itself remains an identifier.</remarks>
    public bool TryRedirect(string target, Document context, out object result)
    {
        var foundObject = target == nameof(Element.Id) || _elementId == ElementId.InvalidElementId ? null : FindObject(context);
        result = foundObject ?? _elementId;

        return foundObject is not null;
    }

    private object? FindObject(Document document)
    {
        return _elementId.Value < 0 ? Category.GetCategory(document, _elementId) : document.GetElement(_elementId);
    }
}
