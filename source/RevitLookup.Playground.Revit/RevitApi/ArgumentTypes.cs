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

using System.Globalization;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.RevitApi;

/// <summary>
///     Determines which texts the parameters of methods accept.
/// </summary>
/// <param name="catalog">The Revit API of the version.</param>
/// <remarks>The texts have the notation that the add-in accepts.</remarks>
internal sealed class ArgumentTypes(ApiCatalog catalog)
{
    private const string NullText = "null";

    /// <summary>
    ///     Determines whether a text describes a value of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="text">The text.</param>
    /// <param name="document">The document of the object, or <see langword="null" />.</param>
    /// <returns><see langword="true" /> if the parameter accepts the text; otherwise, <see langword="false" />.</returns>
    public bool Accepts(ApiParameter parameter, string text, SampleDocument? document)
    {
        return parameter.Type switch
        {
            _ when text == parameter.DefaultValue => true,
            "System.String" or "Autodesk.Revit.DB.ForgeTypeId" => true,
            "System.Boolean" => bool.TryParse(text, out _),
            "System.Byte" => byte.TryParse(text, CultureInfo.InvariantCulture, out _),
            "System.Int16" => short.TryParse(text, CultureInfo.InvariantCulture, out _),
            "System.Int32" => int.TryParse(text, CultureInfo.InvariantCulture, out _),
            "System.Int64" => long.TryParse(text, CultureInfo.InvariantCulture, out _),
            "System.Double" or "System.Single" => double.TryParse(text, CultureInfo.InvariantCulture, out _),
            "System.Guid" => Guid.TryParse(text, out _),
            _ when catalog.GetEnumerationNames(parameter.Type) is { } names => names.Contains(text),
            _ when text is NullText => true,
            "Autodesk.Revit.DB.ElementId" => long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _),
            "Autodesk.Revit.DB.XYZ" => HasCoordinates(text, count: 3),
            "Autodesk.Revit.DB.UV" => HasCoordinates(text, count: 2),
            "Autodesk.Revit.DB.Document" => text.Length == 0 ? document is not null : document?.Host.FindDocument(text) is not null,
            var type => document?.FindElement(text) is { } element && catalog.GetHierarchy(element.Type).Any(elementType => elementType.Name == type)
        };
    }

    private static bool HasCoordinates(string text, int count)
    {
        var coordinates = text.Split(',');

        return coordinates.Length == count && coordinates.All(static coordinate => double.TryParse(coordinate, CultureInfo.InvariantCulture, out _));
    }
}
