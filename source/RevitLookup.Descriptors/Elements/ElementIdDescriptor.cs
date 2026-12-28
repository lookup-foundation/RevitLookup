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

namespace RevitLookup.Descriptors.Elements;

internal sealed class ElementIdDescriptor : Descriptor, IDescriptorRedirector<Document>
{
    /// <summary>
    ///     The upper bound of the IDs of the built-in categories.
    /// </summary>
    /// <remarks>In Revit 2021–2027, <see cref="BuiltInCategory" /> has values from -20034100 to -2000002, and <see cref="BuiltInParameter" /> has values from -1612360 to -1001000.</remarks>
    private const int BuiltInCategoryBound = -2000000;

    private readonly ElementId _elementId;

    public ElementIdDescriptor(ElementId elementId)
    {
        _elementId = elementId;
        Name = elementId.ToString();
    }

    /// <inheritdoc />
    /// <remarks>The ID of an element replaces neither itself in the member <see cref="Element.Id" /> nor <see cref="ElementId.InvalidElementId" />.</remarks>
    public bool TryRedirect(string target, Document context, out object result)
    {
        result = _elementId;
        if (target == nameof(Element.Id) || _elementId == ElementId.InvalidElementId)
        {
            return false;
        }

#if REVIT2024_OR_GREATER
        var isBuiltInCategory = _elementId.Value < BuiltInCategoryBound;
#else
        var isBuiltInCategory = _elementId.IntegerValue < BuiltInCategoryBound;
#endif
        object? targetObject = isBuiltInCategory ? Category.GetCategory(context, _elementId) : context.GetElement(_elementId);
        if (targetObject is null)
        {
            return false;
        }

        result = targetObject;
        return true;
    }
}
