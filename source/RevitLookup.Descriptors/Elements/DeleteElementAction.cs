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

using RevitLookup.Descriptors.Actions;

namespace RevitLookup.Descriptors.Elements;

/// <summary>
///     Deletes an element and the elements that depend on it.
/// </summary>
internal sealed class DeleteElementAction : DescriptorAction<Element, Document>
{
    /// <inheritdoc />
    public override string Id => "delete";

    /// <inheritdoc />
    public override string Name => "Delete";

    /// <inheritdoc />
    public override string Shortcut => "Delete";

    /// <inheritdoc />
    public override bool ChangesModel => true;

    /// <inheritdoc />
    protected override bool CanExecute(Element element, Document? document)
    {
        return element is { IsValidObject: true, Document: { IsLinked: false, IsReadOnly: false } } && DocumentValidation.CanDeleteElement(element.Document, element.Id);
    }

    /// <inheritdoc />
    /// <exception cref="OperationCanceledException">Revit rolled the transaction back.</exception>
    protected override IReadOnlyList<object> Execute(Element element, Document? document)
    {
        var elementDocument = element.Document;
        using var transaction = new Transaction(elementDocument, $"Delete {ElementDescriptor.GetName(element)}");
        transaction.Start();
        elementDocument.Delete(element.Id);

        if (transaction.Commit() == TransactionStatus.RolledBack)
        {
            throw new OperationCanceledException("Revit rolled the deletion back.");
        }

        return [];
    }
}
