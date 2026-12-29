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

using LookupEngine;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Options;

namespace RevitLookup.Descriptors.Sample;

/// <summary>
///     Reads the members and the extensions of an element.
/// </summary>
internal static class ElementReader
{
    /// <summary>
    ///     Reads an element with the specified descriptors.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="descriptors">The descriptors of .NET and of the Revit API.</param>
    /// <returns>The name of the element and one line for each member and each extension.</returns>
    public static IEnumerable<string> Read(Element element, DescriptorMap descriptors)
    {
        var options = new DecomposeOptions<Document>
        {
            Context = element.Document,
            Descriptors = descriptors,
            EnableExtensions = true,
            EnableRedirection = true
        };

        var decomposition = LookupComposer.Decompose(element, options);
        var units = element.Document.GetUnits();

        yield return $"{decomposition.TypeName}: {decomposition.Name}";

        foreach (var member in decomposition.Members)
        {
            yield return $"{member.DeclaringTypeName}.{member.Name}: {GetText(member.Value, units)}";
        }
    }

    private static string GetText(DecomposedValue value, Units units)
    {
        return value.Descriptor is IDescriptorMeasurer { Quantity: var (number, specTypeId) }
            ? $"{value.Name}, {UnitFormatUtils.Format(units, specTypeId, number, forEditing: false)}"
            : value.Name;
    }
}
