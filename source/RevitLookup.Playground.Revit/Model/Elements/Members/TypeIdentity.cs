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
using Bogus;

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Selects the marks and the manufacturers of the types. A system family has no manufacturer.
/// </summary>
internal static class TypeIdentity
{
    /// <summary>
    ///     The manufacturers of the loaded families.
    /// </summary>
    private static readonly Dictionary<string, string[]> Manufacturers = new()
    {
        ["Casework"] = ["Northline Casework", "Harbor Millwork"],
        ["Doors"] = ["Meridian Doors", "Castle Hollow Metal"],
        ["Electrical Fixtures"] = ["Brightwell Electric", "Sentry Devices"],
        ["Furniture"] = ["Alder & Pine", "Studio Fjord", "Form Office"],
        ["Lighting Fixtures"] = ["Lumenhaus", "Brightwell Electric"],
        ["Plumbing Fixtures"] = ["Clearwater Ceramics", "Harbor Sanitary"],
        ["Specialty Equipment"] = ["Vertica Elevators", "Sentry Devices", "Urban Racks"],
        ["Windows"] = ["Meridian Windows", "Skyline Glazing"]
    };

    private static readonly Dictionary<string, string> MarkPrefixes = new()
    {
        ["Walls"] = "WT",
        ["Floors"] = "FT",
        ["Doors"] = "D",
        ["Windows"] = "WN",
        ["Structural Columns"] = "SC",
        ["Structural Framing"] = "SB",
        ["Lighting Fixtures"] = "LT"
    };

    /// <summary>
    ///     Creates the mark of a type.
    /// </summary>
    /// <param name="elementType">The type.</param>
    /// <returns>The mark, which no other type of the category has, or <see langword="null" /> if the type has none.</returns>
    public static string? CreateMark(SampleElement elementType)
    {
        if (!MarkPrefixes.TryGetValue(elementType.Category.Name, out var prefix))
        {
            return null;
        }

        var random = elementType.CreateRandom("Type Mark");

        return string.Create(CultureInfo.InvariantCulture, $"{prefix}{elementType.Index + 1:00}").OrNull(random.Faker, 0.2f);
    }

    /// <summary>
    ///     Selects the manufacturer of a type.
    /// </summary>
    /// <param name="elementType">The type.</param>
    /// <returns>The manufacturer, or <see langword="null" /> if the type has none.</returns>
    public static string? FindManufacturer(SampleElement elementType)
    {
        var random = elementType.CreateRandom("Manufacturer");

        return Manufacturers.TryGetValue(elementType.Category.Name, out var manufacturers) ? random.ArrayElement(manufacturers).OrNull(random.Faker, 0.25f) : null;
    }
}
