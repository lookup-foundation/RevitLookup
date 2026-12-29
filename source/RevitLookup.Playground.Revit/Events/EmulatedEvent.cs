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

using System.Collections.Frozen;
using System.Globalization;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Sessions;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Events;

/// <summary>
///     Represents an event of the emulated Revit with the values of its arguments.
/// </summary>
/// <param name="name">The full name of the event, for example <c>Autodesk.Revit.UI.UIApplication.Idling</c>.</param>
internal sealed class EmulatedEvent(string name)
{
    /// <summary>
    ///     The name of the event that reports a transaction.
    /// </summary>
    public const string DocumentChanged = "Autodesk.Revit.ApplicationServices.Application.DocumentChanged";

    /// <summary>
    ///     The events that a handler can cancel, according to the documentation of the Revit API.
    /// </summary>
    private static readonly FrozenSet<string> CancellableEvents =
    [
        "DocumentClosing", "DocumentCreating", "DocumentOpening", "DocumentPrinting", "DocumentReloadingLatest", "DocumentSaving", "DocumentSavingAs", "DocumentSynchronizingWithCentral",
        "ElementTypeDuplicating", "FamilyLoadingIntoDocument", "FileExporting", "FileImporting", "ViewsExportingByContext"
    ];

    /// <summary>
    ///     Gets the full name of the event.
    /// </summary>
    public string Name => name;

    /// <summary>
    ///     Gets the name of the event without its class.
    /// </summary>
    public string ShortName => GetShortName(name);

    /// <summary>
    ///     Gets or initializes the function that returns the value of a member, or <see langword="null" /> for a member without a specific value.
    /// </summary>
    public Func<string, SampleValue?> Values { get; init; } = static _ => null;

    /// <summary>
    ///     Gets or initializes the text that describes the arguments, or <see langword="null" />.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    ///     Gets or initializes the method of the add-in that caused the event, or <see langword="null" /> for Revit.
    /// </summary>
    public string? CalledFrom { get; init; }

    /// <summary>
    ///     Determines whether a handler can cancel the action of an event.
    /// </summary>
    /// <param name="eventName">The full name of the event.</param>
    /// <returns><see langword="true" /> if a handler can cancel the action; otherwise, <see langword="false" />.</returns>
    public static bool IsCancellable(string eventName)
    {
        return CancellableEvents.Contains(GetShortName(eventName));
    }

    /// <summary>
    ///     Creates the <see cref="EmulatedEvent" /> that reports a transaction.
    /// </summary>
    /// <param name="transaction">The description of the change.</param>
    /// <param name="document">The changed document, or <see langword="null" /> if it is closed.</param>
    /// <returns>The <see cref="EmulatedEvent" />.</returns>
    public static EmulatedEvent CreateDocumentChanged(ModelTransaction transaction, SampleDocument? document)
    {
        return new EmulatedEvent(DocumentChanged)
        {
            Description = transaction switch
            {
                { DeletedElements.Count: > 0 and var deletedCount } => string.Create(CultureInfo.InvariantCulture, $"{transaction.Name}: {deletedCount:N0} deleted"),
                { AddedElements.Count: > 0 and var addedCount } => string.Create(CultureInfo.InvariantCulture, $"{transaction.Name}: {addedCount:N0} added"),
                _ => string.Create(CultureInfo.InvariantCulture, $"{transaction.Name}: {transaction.ModifiedElements.Count:N0} modified")
            },
            CalledFrom = transaction.CalledFrom,
            Values = memberName => memberName switch
            {
                "GetTransactionNames" => transaction.Name,
                "GetAddedElementIds" => Collection(transaction.AddedElements),
                "GetModifiedElementIds" => Collection(transaction.ModifiedElements),
                "GetDeletedElementIds" => Collection(transaction.DeletedElements.Select(static element => new SampleObject("Autodesk.Revit.DB.ElementId", element.Key)).ToArray()),
                "Operation" => Enumeration(transaction.IsUndone ? "TransactionUndone" : "TransactionCommitted"),
                "GetDocument" => document is null ? NullObject : document,
                _ => null
            }
        };
    }

    private static string GetShortName(string eventName)
    {
        return eventName[(eventName.LastIndexOf('.') + 1)..];
    }
}
