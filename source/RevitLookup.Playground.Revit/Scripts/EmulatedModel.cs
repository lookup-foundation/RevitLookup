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

using System.Globalization;
using RevitLookup.Inspection.Elements;
using RevitLookup.Inspection.Objects;
using RevitLookup.Inspection.Values;

namespace RevitLookup.Playground.Revit.Scripts;

/// <summary>
///     Represents the active document of the emulated Revit for a script.
/// </summary>
/// <remarks>The emulator has no Revit API. A script reads and changes the elements of the sample with this class.</remarks>
public static class EmulatedModel
{
    private const string TransactionName = "Edit parameters";

    private static readonly RevitParameters Parameters = new(new RevitUnits());

    private static Document? ActiveDocument => RevitContext.Session is null ? throw new InvalidOperationException("Only the thread of a script reads the emulated model.") : RevitContext.ActiveDocument;

    /// <summary>
    ///     Gets an element of the active document.
    /// </summary>
    /// <param name="elementId">The ID of the element.</param>
    /// <returns>The element, whose members <c>Dump</c> prints.</returns>
    /// <exception cref="ArgumentException">The document has no element with the ID.</exception>
    /// <exception cref="InvalidOperationException">Another thread than the one of the script calls the method.</exception>
    public static object GetElement(long elementId)
    {
        return FindElement(elementId);
    }

    /// <summary>
    ///     Gets the elements of a category.
    /// </summary>
    /// <param name="category">The name of the category, for example <c>Walls</c>.</param>
    /// <returns>The elements in the order of the document.</returns>
    /// <exception cref="InvalidOperationException">Another thread than the one of the script calls the method.</exception>
    public static IReadOnlyList<object> GetElements(string category)
    {
        return ActiveDocument is { } document ? [.. document.m_proxy.GetElements(category).Select(static element => element.Object)] : [];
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
        var element = FindElement(elementId);
        var parameter = (Parameter?)Parameters.FindParameter(element, name) ?? throw new ArgumentException($"The element has no parameter '{name}'.");

        using var transaction = new Transaction(element.Document, TransactionName);
        transaction.Start();

        if (parameter.IsReadOnly || !Parameters.TryWriteParameter(parameter, value, out _))
        {
            throw new ArgumentException($"The parameter '{name}' doesn't accept the value '{value}'.");
        }

        return transaction.Commit() is TransactionStatus.Committed;
    }

    private static Element FindElement(long elementId)
    {
        return ActiveDocument?.GetElement(elementId.ToElementId()) ?? throw new ArgumentException($"The document has no element '{elementId.ToString(CultureInfo.InvariantCulture)}'.");
    }
}
