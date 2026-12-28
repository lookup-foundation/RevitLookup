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

namespace RevitLookup.Architecture.Tests.Descriptors;

/// <summary>
///     Contains the commands that the context menu of RevitLookup 2027.0.4 shows for an object.
/// </summary>
/// <remarks>
///     The window edits the value of a parameter through the contract <c>editing/write</c>.
///     The other commands of the menu copy a text, open the help, or read a member again, and they don't depend on the type of the object.
/// </remarks>
internal static class ReleasedActions
{
    /// <summary>
    ///     The descriptors of the types that the command <c>Visualize</c> draws in the views.
    /// </summary>
    /// <remarks>The descriptor of a cylindrical face derives from the descriptor of a face.</remarks>
    public static readonly string[] VisualizedDescriptors =
    [
        "BoundingBoxXyzDescriptor",
        "CurveDescriptor",
        "CurveLoopDescriptor",
        "EdgeDescriptor",
        "FaceDescriptor",
        "MeshDescriptor",
        "SolidDescriptor",
        "XyzDescriptor"
    ];

    /// <summary>
    ///     The types of the geometry that Revit 2023 and later selects by a reference.
    /// </summary>
    private static readonly string[] SelectableGeometry =
    [
        "Autodesk.Revit.DB.Curve",
        "Autodesk.Revit.DB.CurveLoop",
        "Autodesk.Revit.DB.Edge",
        "Autodesk.Revit.DB.Face",
        "Autodesk.Revit.DB.Solid"
    ];

    /// <summary>
    ///     Returns the commands of the specified version of Revit.
    /// </summary>
    /// <param name="revitVersion">The year of the version, for example, 2027.</param>
    public static IEnumerable<RegisteredAction> GetActions(int revitVersion)
    {
        yield return new RegisteredAction(Type: "Autodesk.Revit.DB.Element", ActionId: "select");
        yield return new RegisteredAction(Type: "Autodesk.Revit.DB.Element", ActionId: "show");
        yield return new RegisteredAction(Type: "Autodesk.Revit.DB.Element", ActionId: "delete");
        yield return new RegisteredAction(Type: "Autodesk.Revit.UI.RevitCommandId", ActionId: "runInRevit");

        if (revitVersion < 2023)
        {
            yield break;
        }

        yield return new RegisteredAction(Type: "Autodesk.Revit.DB.Reference", ActionId: "select");
        foreach (var type in SelectableGeometry)
        {
            yield return new RegisteredAction(type, ActionId: "select");
            yield return new RegisteredAction(type, ActionId: "show");
        }
    }
}
