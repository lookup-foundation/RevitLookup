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
using Autodesk.Revit.DB.Events;

namespace RevitLookup.Descriptors.Documents;

internal sealed class DocumentChangedEventArgsDescriptor : Descriptor, IDescriptorConfigurator
{
    public DocumentChangedEventArgsDescriptor(DocumentChangedEventArgs eventArgs)
    {
        var transactionNames = string.Join(", ", eventArgs.GetTransactionNames());
        var changes = string.Join(", ", GetChanges(eventArgs));

        Description = transactionNames.Length > 0 && changes.Length > 0 ? $"{transactionNames}: {changes}" : transactionNames + changes;
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(DocumentChangedEventArgs.Dispose)).Disable();
    }

    private static IEnumerable<string> GetChanges(DocumentChangedEventArgs eventArgs)
    {
        (int Count, string Label)[] changes =
        [
            (eventArgs.GetAddedElementIds().Count, "added"),
            (eventArgs.GetModifiedElementIds().Count, "modified"),
            (eventArgs.GetDeletedElementIds().Count, "deleted")
        ];

        return changes
            .Where(static change => change.Count > 0)
            .Select(static change => string.Format(CultureInfo.InvariantCulture, "{0:N0} {1}", change.Count, change.Label));
    }
}
