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

namespace RevitLookup.Playground.Revit.Model.Building;

/// <summary>
///     Divides the walls of a document between their doors and their windows.
/// </summary>
/// <remarks>The parts of one wall don't overlap.</remarks>
internal sealed class WallOpenings
{
    private readonly Dictionary<SampleFamilyInstance, WallPart> _parts = [];
    private readonly ILookup<SampleElement, SampleFamilyInstance> _openings;

    /// <summary>
    ///     Initializes a new instance of the <see cref="WallOpenings" /> class.
    /// </summary>
    /// <param name="walls">The walls of the original model.</param>
    /// <param name="openings">The doors and the windows of the original model.</param>
    public WallOpenings(IReadOnlyList<SampleWall> walls, IReadOnlyList<SampleFamilyInstance> openings)
    {
        var freeLengths = new Dictionary<SampleWall, double>();
        var hosts = new Dictionary<SampleFamilyInstance, SampleWall>();
        foreach (var opening in openings)
        {
            if (FindWall(opening) is { } wall)
            {
                hosts.Add(opening, wall);
                freeLengths[wall] = GetFreeLength(wall) - GetRequiredLength(opening);
            }
        }

        _openings = hosts.ToLookup(static SampleElement (host) => host.Value, static host => host.Key);

        foreach (var (wall, length) in freeLengths)
        {
            var start = OpeningLayout.WallMargin;
            var shareOfFreeLength = length / _openings[wall].Count();
            foreach (var opening in _openings[wall])
            {
                _parts.Add(opening, new WallPart(wall, start, shareOfFreeLength));
                start += GetRequiredLength(opening) + shareOfFreeLength;
            }
        }

        // The openings start from different walls
        SampleWall? FindWall(SampleFamilyInstance opening)
        {
            return Enumerable.Range(0, walls.Count).Select(offset => walls[(opening.Index * 3 + offset) % walls.Count]).FirstOrDefault(wall => OpeningLayout.CanContain(wall, opening) && GetFreeLength(wall) >= GetRequiredLength(opening));
        }

        double GetFreeLength(SampleWall wall)
        {
            return freeLengths.TryGetValue(wall, out var freeLength) ? freeLength : WallLayout.GetLength(wall) - OpeningLayout.WallMargin;
        }
    }

    /// <summary>
    ///     Finds the part of a wall that contains an opening.
    /// </summary>
    /// <param name="opening">The door or the window.</param>
    /// <returns>The part, or <see langword="null" /> if no wall contains the opening.</returns>
    public WallPart? FindPart(SampleFamilyInstance opening)
    {
        return _parts.GetValueOrDefault(opening);
    }

    /// <summary>
    ///     Selects the doors and the windows of a wall.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <returns>The doors and the windows of the original model.</returns>
    public IEnumerable<SampleFamilyInstance> GetOpenings(SampleElement wall)
    {
        return _openings[wall];
    }

    private static double GetRequiredLength(SampleFamilyInstance opening)
    {
        return OpeningLayout.GetSize(opening.Name).Width + OpeningLayout.WallMargin;
    }

    /// <summary>
    ///     Represents the part of a wall for one opening.
    /// </summary>
    /// <param name="Wall">The wall.</param>
    /// <param name="StartMeters">The distance from the start of the location line to the first place of the opening.</param>
    /// <param name="FreeMeters">The distance between the first and the last place of the opening.</param>
    internal sealed record WallPart(SampleWall Wall, double StartMeters, double FreeMeters);
}
