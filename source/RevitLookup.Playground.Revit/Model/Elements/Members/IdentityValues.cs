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
///     Selects the marks, the comments, the groups, and the design options of the elements. Only a part of the elements has them.
/// </summary>
internal static class IdentityValues
{
    private static readonly string[] Comments =
    [
        "Check on site",
        "Coordinate with the ducts",
        "Confirm the finish with the owner",
        "Verify the dimension on site",
        "Provide blocking for the equipment",
        "Align with the grid line",
        "Match the existing condition",
        "Hold for the tenant decision",
        "See the structural drawings",
        "Protect during the demolition",
        "Submit a sample for approval",
        "Installed by the vendor"
    ];

    private static readonly string[] TypeComments = ["Office standard", "Basis of design", "Confirm the lead time", "Approved substitute accepted", "Use only above grade", "Replaces the type of the previous phase"];

    /// <summary>
    ///     The categories with marks that a person assigns, and the letters before the numbers.
    /// </summary>
    private static readonly Dictionary<string, (string Prefix, float Share)> Marks = new()
    {
        ["Walls"] = ("W", 0.2f),
        ["Structural Columns"] = ("C", 0.85f),
        ["Structural Framing"] = ("B", 0.6f),
        ["Specialty Equipment"] = ("EQ", 0.7f),
        ["Plumbing Fixtures"] = ("P", 0.5f),
        ["Lighting Fixtures"] = ("L", 0.4f),
        ["Curtain Panels"] = ("CP", 0.1f),
        ["Furniture"] = ("F", 0.15f),
        ["Casework"] = ("CW", 0.3f)
    };

    private static readonly string[] GroupedCategories = ["Casework", "Electrical Fixtures", "Furniture", "Lighting Fixtures", "Plumbing Fixtures"];
    private static readonly string[] OptionCategories = ["Casework", "Furniture", "Generic Models", "Planting", "Walls"];

    /// <summary>
    ///     Creates the mark of an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The mark, which no other element of the category has, or <see langword="null" /> if the element has none.</returns>
    public static string? CreateMark(SampleElement element)
    {
        if (!Marks.TryGetValue(element.Category.Name, out var mark))
        {
            return null;
        }

        var random = element.CreateRandom(SampleParameter.MarkName);

        return string.Create(CultureInfo.InvariantCulture, $"{mark.Prefix}-{element.Index + 1:000}").OrNull(random.Faker, 1 - mark.Share);
    }

    /// <summary>
    ///     Creates the comment on an element.
    /// </summary>
    /// <param name="element">The element or the type.</param>
    /// <returns>The comment, or <see langword="null" /> if the element has none.</returns>
    public static string? CreateComment(SampleElement element)
    {
        var random = element.CreateRandom("Comments");

        return random.ArrayElement(element is SampleElementType ? TypeComments : Comments).OrNull(random.Faker, 0.85f);
    }

    /// <summary>
    ///     Selects the group that contains an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The group, or <see langword="null" /> if the element is in none.</returns>
    public static ProjectElement? FindGroup(SampleElement element)
    {
        var random = element.CreateRandom("GroupId");

        return GroupedCategories.Contains(element.Category.Name) ? ProjectElement.CreateGroup(element.Document, random.Int(0, ProjectElement.GroupCount - 1)).OrNull(random.Faker, 0.85f) : null;
    }

    /// <summary>
    ///     Selects the design option that contains an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The design option, or <see langword="null" /> if the element is in the main model. A door, a window, and a panel are in the option of their wall.</returns>
    public static ProjectElement? FindDesignOption(SampleElement element)
    {
        if (element is SampleWall { StackedOwner: { } owner })
        {
            return FindDesignOption(owner);
        }

        if (element is SampleFamilyInstance instance && instance.FindHost() is { } host)
        {
            return FindDesignOption(host);
        }

        var random = element.CreateRandom("DesignOption");

        return OptionCategories.Contains(element.Category.Name) ? ProjectElement.CreateDesignOption(element.Document, random.Int(0, ProjectElement.DesignOptionCount - 1)).OrNull(random.Faker, 0.92f) : null;
    }

    /// <summary>
    ///     Selects the assembly that contains an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The assembly, or <see langword="null" /> if the element is in none.</returns>
    public static ProjectElement? FindAssembly(SampleElement element)
    {
        var random = element.CreateRandom("AssemblyInstanceId");

        return element.Category.Name.StartsWith("Structural", StringComparison.Ordinal) ? ProjectElement.CreateAssembly(element.Document, random.Int(0, ProjectElement.AssemblyCount - 1)).OrNull(random.Faker, 0.9f) : null;
    }
}
