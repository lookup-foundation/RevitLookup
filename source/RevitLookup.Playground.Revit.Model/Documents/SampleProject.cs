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

using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.Model.Documents;

/// <summary>
///     Represents a project that a person opens.
/// </summary>
/// <param name="Name">The name of the file, or the title of a project without a file.</param>
/// <param name="Size">The size of the model.</param>
/// <param name="Variant">The variant of the values, from 1. Two projects of one size and of different variants have the same IDs and different values.</param>
internal sealed record SampleProject(string Name, ModelSize Size, int Variant)
{
    /// <summary>
    ///     The name of the first file.
    /// </summary>
    /// <remarks>The names of its links in <see cref="SampleCategory" /> start with the same words.</remarks>
    private const string FirstFileName = "Snowdon Towers Sample Architectural";

    private static readonly string[] Places = ["Canal", "Forest", "Harbor", "Hillside", "Lakeside", "Meadow", "Orchard", "Parkside", "Riverside", "Valley"];
    private static readonly string[] Buildings = ["Apartments", "Community Center", "Fire Station", "Laboratory", "Library", "Office Tower", "Primary School", "Sports Hall", "Town Hall", "Warehouse"];

    private static readonly string[] FileNames = [FirstFileName, .. SampleRandom.Create("Files").Shuffle(Places.SelectMany(static place => Buildings.Select(building => $"{place} {building}")))];

    /// <summary>
    ///     Creates a <see cref="SampleProject" /> with the name that Revit gives it.
    /// </summary>
    /// <param name="size">The size of the model.</param>
    /// <param name="number">The number of the project, from 1.</param>
    /// <returns>The <see cref="SampleProject" />. Two empty projects, or two projects with files, have different names if their numbers are different.</returns>
    public static SampleProject Create(ModelSize size, int number)
    {
        if (size is ModelSize.Empty)
        {
            return new SampleProject($"Project{number}", size, number);
        }

        var (copy, index) = Math.DivRem(number - 1, FileNames.Length);

        return new SampleProject(copy == 0 ? $"{FileNames[index]}.rvt" : $"{FileNames[index]} ({copy + 1}).rvt", size, number);
    }
}
