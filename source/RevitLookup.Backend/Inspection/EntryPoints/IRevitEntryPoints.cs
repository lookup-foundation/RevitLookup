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

namespace RevitLookup.Backend.Inspection.EntryPoints;

/// <summary>
///     Defines a contract that lists the objects that the Revit API starts from.
/// </summary>
/// <remarks>Only the Revit thread calls the members.</remarks>
internal interface IRevitEntryPoints
{
    /// <summary>
    ///     Gets the running Revit. Its children are the other entry points.
    /// </summary>
    EntryPoint Root { get; }

    /// <summary>
    ///     Finds the object that a path starts from.
    /// </summary>
    /// <param name="pathStart">The first name of the path.</param>
    /// <returns>The object, or <see langword="null" /> if no entry point has the name.</returns>
    object? Find(string pathStart);

    /// <summary>
    ///     Checks whether an object belongs to the application and to no document.
    /// </summary>
    /// <param name="value">The object, or a collection with the objects of one class.</param>
    /// <returns><see langword="true" /> if the object exists without an open document; otherwise, <see langword="false" />.</returns>
    bool IsApplicationObject(object value);
}
