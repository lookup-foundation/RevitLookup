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

using JetBrains.Annotations;

// ReSharper disable CheckNamespace
// ReSharper disable InconsistentNaming

namespace Autodesk.Revit.DB;

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public enum BuiltInParameter
{
    ALL_MODEL_MARK = -1001203,
    DOOR_NUMBER = -1001203,
    CURVE_ELEM_LENGTH = -1004005
}

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public enum BuiltInCategory
{
    OST_Walls = -2000011
}

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class ForgeTypeId
{
    public static string Empty => "";
}

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public static class SpecTypeId
{
    public static ForgeTypeId Length => new();

    public static class Boolean
    {
        public static ForgeTypeId YesNo => new();
    }
}

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public static class UnitTypeId
{
    public static ForgeTypeId Millimeters => new();
}
