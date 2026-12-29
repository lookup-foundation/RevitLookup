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

namespace RevitLookup.Playground.Revit.Scripts;

/// <summary>
///     Represents the document of the emulated Revit for a script.
/// </summary>
/// <remarks>The emulator has no Revit API. A script reads and changes the elements of the sample with this class.</remarks>
public static class EmulatedModel
{
    [ThreadStatic]
    private static ScriptChanges? _changes;

    /// <summary>
    ///     Gets an element of the open document.
    /// </summary>
    /// <param name="elementId">The ID of the element.</param>
    /// <returns>The element, whose members <c>Dump</c> prints.</returns>
    /// <exception cref="ArgumentException">The document has no element with the ID.</exception>
    /// <exception cref="InvalidOperationException">Another thread than the one of the script calls the method.</exception>
    public static object GetElement(long elementId)
    {
        return GetChanges().FindElement(elementId);
    }

    /// <summary>
    ///     Gets the elements of a category.
    /// </summary>
    /// <param name="category">The name of the category, for example <c>Walls</c>.</param>
    /// <returns>The elements in the order of the document.</returns>
    /// <exception cref="InvalidOperationException">Another thread than the one of the script calls the method.</exception>
    public static IReadOnlyList<object> GetElements(string category)
    {
        return GetChanges().GetElements(category);
    }

    /// <summary>
    ///     Writes a parameter in a transaction.
    /// </summary>
    /// <param name="elementId">The ID of the element.</param>
    /// <param name="name">The name of the parameter.</param>
    /// <param name="value">The value in the units of the project.</param>
    /// <returns><see langword="true" /> if the emulated Revit committed the transaction; otherwise, <see langword="false" />.</returns>
    /// <exception cref="ArgumentException">The element or the parameter doesn't exist, or the parameter doesn't accept the value.</exception>
    /// <exception cref="InvalidOperationException">Another thread than the one of the script calls the method.</exception>
    public static bool SetParameter(long elementId, string name, string value)
    {
        return GetChanges().SetParameter(elementId, name, value);
    }

    /// <summary>
    ///     Selects the changes of the script that runs on this thread.
    /// </summary>
    /// <param name="changes">The changes, or <see langword="null" /> after the end of the script.</param>
    internal static void SetChanges(ScriptChanges? changes)
    {
        _changes = changes;
    }

    private static ScriptChanges GetChanges()
    {
        return _changes ?? throw new InvalidOperationException("Only the thread of a script reads the emulated model.");
    }
}
