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

using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Playground.Revit.Model.Inspection;

/// <summary>
///     Converts the texts of arguments to the values of the emulated Revit.
/// </summary>
internal sealed class EmulatedArguments : IRevitArguments<Document>
{
    /// <inheritdoc />
    public ArgumentKind GetArgumentKind(Type type)
    {
        return type switch
        {
            _ when type == typeof(ElementId) || typeof(Element).IsAssignableFrom(type) => ArgumentKind.ElementId,
            _ when type == typeof(Category) => ArgumentKind.CategoryId,
            _ when type == typeof(ForgeTypeId) => ArgumentKind.ForgeTypeId,
            _ when type == typeof(XYZ) => ArgumentKind.Vector,
            _ when type == typeof(UV) => ArgumentKind.Uv,
            _ => ArgumentKind.Unsupported
        };
    }

    /// <inheritdoc />
    public bool IsDocumentObject(Type type)
    {
        return type == typeof(Category) || typeof(Element).IsAssignableFrom(type);
    }

    /// <inheritdoc />
    public object? ParseArgument(string text, Type type, Document? document)
    {
        var id = ArgumentText.ParseId(text);

        return GetArgumentKind(type) switch
        {
            ArgumentKind.ElementId when type == typeof(ElementId) => id is { } elementId ? new ElementId(elementId) : null,
            ArgumentKind.ElementId => (id is { } elementId ? document?.m_proxy.FindElement(elementId) : document?.m_proxy.FindElement(text))?.Object is { } element && type.IsInstanceOfType(element) ? element : null,
            ArgumentKind.CategoryId => id is { } categoryId ? document?.m_proxy.FindCategory((BuiltInCategory)categoryId) : null,
            ArgumentKind.ForgeTypeId => new ForgeTypeId(text),
            ArgumentKind.Vector when ArgumentText.ParseCoordinates(text) is [var x, var y, var z] => new XYZ(x, y, z),
            ArgumentKind.Uv when ArgumentText.ParseCoordinates(text) is [var u, var v] => new UV(u, v),
            _ => null
        };
    }
}
