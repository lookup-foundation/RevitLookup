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

using System.Collections;

namespace RevitLookup.Backend.Inspection.EntryPoints;

/// <summary>
///     Defines a contract that returns the objects of the application and the collections with the registered objects.
/// </summary>
/// <remarks>Only the Revit thread calls the members.</remarks>
internal interface IRevitRegistries
{
    /// <summary>
    ///     Gets the running Revit.
    /// </summary>
    /// <remarks>The text of the object is the name of Revit with its version.</remarks>
    object Revit { get; }

    /// <summary>
    ///     Gets the application without its interface.
    /// </summary>
    object Application { get; }

    /// <summary>
    ///     Gets the application with its interface.
    /// </summary>
    object UIApplication { get; }

    /// <summary>
    ///     Gets the application that an add-in receives when Revit starts.
    /// </summary>
    object UIControlledApplication { get; }

    /// <summary>
    ///     Gets the ribbon.
    /// </summary>
    object Ribbon { get; }

    /// <summary>
    ///     Gets the commands that an add-in can start.
    /// </summary>
    IEnumerable Commands { get; }

    /// <summary>
    ///     Gets the performance adviser.
    /// </summary>
    object PerformanceAdviser { get; }

    /// <summary>
    ///     Gets the rules of <see cref="PerformanceAdviser" />.
    /// </summary>
    IEnumerable Rules { get; }

    /// <summary>
    ///     Gets the updaters that the add-ins registered.
    /// </summary>
    IEnumerable Updaters { get; }

    /// <summary>
    ///     Gets the schemas of the extensible storage.
    /// </summary>
    IEnumerable Schemas { get; }

    /// <summary>
    ///     Gets the services that an add-in can extend.
    /// </summary>
    IEnumerable ExternalServices { get; }

    /// <summary>
    ///     Returns the name of a tab, a panel, a button, a rule, an updater, a schema, or an external service.
    /// </summary>
    /// <param name="registeredObject">The object.</param>
    /// <returns>The name, or <see langword="null" /> if the object has none.</returns>
    string? GetName(object registeredObject);

    /// <summary>
    ///     Returns the text that identifies a command or a schema.
    /// </summary>
    /// <param name="registeredObject">The command or the schema.</param>
    /// <returns>The name of the command in the Revit API or the GUID of the schema.</returns>
    string GetKey(object registeredObject);

    /// <summary>
    ///     Checks whether an object belongs to the application and to no document.
    /// </summary>
    /// <param name="value">The object, or a collection with the objects of one class.</param>
    /// <returns><see langword="true" /> if the object exists without an open document; otherwise, <see langword="false" />.</returns>
    bool IsApplicationObject(object value);
}
