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

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the warnings of a document.
/// </summary>
internal static class DocumentWarnings
{
    private static readonly (string Text, string Category, int ElementCount)[] Warnings =
    [
        ("Highlighted walls overlap. One of them may be ignored when Revit finds room boundaries.", "Walls", 2),
        ("A wall and a room separation line overlap. One of them may be ignored when Revit finds room boundaries.", "Walls", 1),
        ("There are identical instances in the same place. This will result in double counting in schedules.", "Furniture", 2),
        ("Highlighted floors overlap.", "Floors", 2),
        ("Insert conflicts with joined Wall.", "Doors", 1),
        ("Insert conflicts with joined Wall.", "Windows", 1)
    ];

    /// <summary>
    ///     Creates the warnings.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The warnings, or an empty list for a new project.</returns>
    public static IList<FailureMessage> Create(SampleDocument document)
    {
        var random = document.CreateRandom($"{document.Name}/Warnings");
        var count = document.Walls.Count == 0 ? 0 : random.Int(5, 15);

        return
        [
            .. Enumerable.Range(0, count).Select(_ =>
            {
                var warning = random.ArrayElement(Warnings);
                var elements = document.GetElements(warning.Category);
                var firstIndex = random.Int(0, elements.Count - warning.ElementCount);

                return new FailureMessage(warning.Text, FailureSeverity.Warning, [.. elements.Skip(firstIndex).Take(warning.ElementCount)]);
            })
        ];
    }
}
