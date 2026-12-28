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

#if REVIT2026_OR_GREATER
namespace RevitLookup.Descriptors.Elements;

/// <summary>
///     Determines whether the running version of Revit can link coordination models.
/// </summary>
internal static class CoordinationModels
{
    /// <summary>
    ///     Gets a value indicating whether the Revit API contains the methods for the links to coordination models.
    /// </summary>
    /// <remarks>Revit 2026.3 introduced the methods. An add-in for Revit 2026 also starts in the earlier updates.</remarks>
    public static bool IsSupported { get; } = typeof(Element).Assembly.GetType("Autodesk.Revit.DB.ExternalData.CoordinationModelLinkUtils") is not null;
}
#endif
