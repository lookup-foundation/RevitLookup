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

using RevitLookup.Playground.Revit.Model;

namespace RevitLookup.Playground.Revit.Inspection;

/// <summary>
///     Represents the time and the memory of a call in the sample.
/// </summary>
/// <param name="Milliseconds">The time.</param>
/// <param name="AllocatedBytes">The memory.</param>
/// <remarks>The numbers are a part of the sample. They show the difference between a slow and a fast member.</remarks>
internal readonly record struct MemberCost(double Milliseconds, long AllocatedBytes)
{
    private static readonly Dictionary<string, MemberCost> SlowMembers = new()
    {
        ["BoundingBox"] = new MemberCost(2.21, 1_152),
        ["EvaluateAllParameterValues"] = new MemberCost(8.62, 94_208),
        ["FindInserts"] = new MemberCost(1.47, 3_328),
        ["Geometry"] = new MemberCost(21.4, 486_400),
        ["GetDependentElements"] = new MemberCost(5.9, 12_288),
        ["GetElements"] = new MemberCost(68.3, 1_204_224),
        ["GetEntity"] = new MemberCost(0.61, 5_120),
        ["GetJoinedElements"] = new MemberCost(0.84, 1_664),
        ["GetMaterialArea"] = new MemberCost(1.1, 2_048),
        ["GetMaterialVolume"] = new MemberCost(1.2, 2_048),
        ["GetValidTypes"] = new MemberCost(3.1, 9_216),
        ["Location"] = new MemberCost(0.31, 416),
        ["Parameters"] = new MemberCost(0.42, 7_680)
    };

    /// <summary>
    ///     Finds the cost of a member.
    /// </summary>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The cost.</returns>
    public static MemberCost Get(string memberName)
    {
        if (SlowMembers.TryGetValue(memberName, out var cost))
        {
            return cost;
        }

        var hash = StableHash.Compute(memberName);

        return new MemberCost(0.002 + hash % 25 / 1000d, 24 + hash % 5 * 32);
    }
}
