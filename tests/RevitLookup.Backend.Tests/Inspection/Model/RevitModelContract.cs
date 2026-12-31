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

using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Backend.Editing;
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Identifiers;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Defines the tests that the implementations of the documents, the objects, the parameters, the arguments, and the transactions of one Revit pass.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
internal abstract class RevitModelContract<TDocument> where TDocument : class
{
    private const string UnknownDocumentId = "d:999";
    private const long UnknownElementId = 999_999_999;
    private const string CategoryPath = "BuiltInCategory.OST_Walls";

    /// <summary>
    ///     Gets the services with the tested implementations.
    /// </summary>
    protected abstract IServiceProvider Services { get; }

    /// <summary>
    ///     Gets an open document.
    /// </summary>
    protected abstract TDocument Document { get; }

    /// <summary>
    ///     Gets a document that an element of the open one shows.
    /// </summary>
    protected abstract TDocument LinkedDocument { get; }

    /// <summary>
    ///     Gets the IDs of two elements in the document.
    /// </summary>
    /// <remarks>The first element has a parameter with the name <c>Mark</c>.</remarks>
    protected abstract (long First, long Second) ElementIds { get; }

    private IRevitDocuments<TDocument> Documents => Services.GetRequiredService<IRevitDocuments<TDocument>>();
    private ObjectPaths<TDocument> Paths => Services.GetRequiredService<ObjectPaths<TDocument>>();
    private IRevitObjects<TDocument> Objects => Services.GetRequiredService<IRevitObjects<TDocument>>();
    private IRevitIdentifiers<TDocument> Identifiers => Services.GetRequiredService<IRevitIdentifiers<TDocument>>();
    private IRevitElements<TDocument> Elements => Services.GetRequiredService<IRevitElements<TDocument>>();
    private ElementParameters<TDocument> Parameters => Services.GetRequiredService<ElementParameters<TDocument>>();
    private IRevitArguments<TDocument> Arguments => Services.GetRequiredService<IRevitArguments<TDocument>>();
    private IRevitTransactions<TDocument> Transactions => Services.GetRequiredService<IRevitTransactions<TDocument>>();
    private object Element => Elements.FindElement(Document, ElementIds.First)!;

    [Test]
    public async Task FindDocument_Identifier_ReturnsOnlyOpenDocument()
    {
        // Act
        var (id, foundId, unknownDocument) = Run(() =>
        {
            var documentId = Documents.GetDocumentId(Document);

            return (documentId, Documents.GetDocumentId(Documents.FindDocument(documentId)!), Documents.FindDocument(UnknownDocumentId));
        });

        // Assert
        await Assert.That(foundId).IsEqualTo(id);
        await Assert.That(unknownDocument).IsNull();
    }

    [Test]
    public async Task OpenDocuments_ClosedDocument_IsAbsent()
    {
        // Arrange
        var document = Document;
        var documentsBefore = Run(() => Documents.OpenDocuments.ToArray());

        // Act
        Close();

        // Assert
        await Assert.That(documentsBefore).Contains(document);
        await Assert.That(Run(() => Documents.OpenDocuments)).DoesNotContain(document);
    }

    [Test]
    public async Task CloseDocument_OpenDocument_RaisesEvent()
    {
        // Arrange
        var document = Document;
        var id = Run(() => Documents.GetDocumentId(document));
        var closedCount = 0;
        Documents.DocumentClosed += (_, _) => closedCount++;

        // Act
        Close();

        // Assert
        await Assert.That(closedCount).IsEqualTo(1);
        await Assert.That(Run(() => Documents.IsOpen(document))).IsFalse();
        await Assert.That(Run(() => Documents.FindDocument(id))).IsNull();
    }

    [Test]
    public async Task FindLink_OpenAndLinkedDocument_ReturnsElementOnlyForLinkedOne()
    {
        // Act
        var (openLink, link, elementDocument) = Run(() =>
        {
            var documentLink = Documents.FindLink(LinkedDocument);

            return (Documents.FindLink(Document), documentLink, documentLink is null ? null : Objects.GetDocument(documentLink.Element));
        });

        // Assert
        await Assert.That(openLink).IsNull();
        await Assert.That(link?.Host).IsEqualTo(Document);
        await Assert.That(elementDocument).IsEqualTo(Document);
    }

    [Test]
    public async Task FindElement_Id_ReturnsOnlyExistingElement()
    {
        // Act
        var (id, documentId, unknownElement) = Run(() => (Elements.GetElementId(Element), Documents.GetDocumentId(Objects.GetDocument(Element)!), Elements.FindElement(Document, UnknownElementId)));

        // Assert
        await Assert.That(id).IsEqualTo(ElementIds.First);
        await Assert.That(documentId).IsEqualTo(Run(() => Documents.GetDocumentId(Document)));
        await Assert.That(unknownElement).IsNull();
    }

    [Test]
    public async Task GetStart_DocumentAndElement_SelectsSameObject()
    {
        // Act
        var (identities, foundIdentities) = Run(() =>
        {
            object[] objects = [Document, Element];

            return (objects.Select(GetIdentity).ToArray(), objects.Select(value => GetIdentity(Paths.FindStart(Paths.GetStart(value)!, Document)!)).ToArray());
        });

        // Assert
        await Assert.That(foundIdentities).IsEquivalentTo(identities);
        await Assert.That(Run(() => Paths.FindStart("Missing", Document))).IsNull();
    }

    [Test]
    public async Task FindObject_IdentifierWithoutDocument_RejectsOnlyObjectOfDocument()
    {
        // Act
        var (category, unit, unknownObject) = Run(() => (Identifiers.FindObject(CategoryPath, Document), Identifiers.FindObject("UnitTypeId.Millimeters", document: null), Identifiers.FindObject("UnitTypeId.Missing", Document)));
        var act = () => Run(() => Identifiers.FindObject(CategoryPath, document: null));

        // Assert
        await Assert.That(category).IsNotNull();
        await Assert.That(unit).IsNotNull();
        await Assert.That(unknownObject).IsNull();
        var exception = await Assert.That(act).Throws<ContractException>();
        await Assert.That(exception!.Error).IsEqualTo(new DocumentClosedError());
    }

    [Test]
    public async Task GetIdentity_SameAndAnotherElement_DistinguishesThem()
    {
        // Act
        var (first, again, second) = Run(() => (GetIdentity(Element), GetIdentity(Element), GetIdentity(Elements.FindElement(Document, ElementIds.Second)!)));

        // Assert
        await Assert.That(first).IsNotNull();
        await Assert.That(again).IsEqualTo(first);
        await Assert.That(second).IsNotEqualTo(first);
    }

    [Test]
    public async Task FindParameter_KeyOfEachParameter_ReturnsItsParameter()
    {
        // Act
        var (parameters, foundParameters) = Run(() =>
        {
            var declarations = Parameters.GetParameters(Element).Select(parameter => Parameters.Describe(parameter, Element)).ToArray();

            return (declarations, declarations.Select(declaration => Parameters.Describe(Parameters.FindParameter(Element, declaration.BuiltInParameter ?? declaration.Guid?.ToString() ?? declaration.Name)!, Element)).ToArray());
        });

        // Assert
        await Assert.That(parameters).IsNotEmpty().And.All(static parameter => parameter is { Kind: MemberKind.Parameter, State: MemberState.Pending, Value: null });
        await Assert.That(foundParameters).IsEquivalentTo(parameters);
        await Assert.That(Run(() => Parameters.FindParameter(Element, "Missing"))).IsNull();
    }

    [Test]
    public async Task ParseArgument_IdOfElement_ReturnsElement()
    {
        // Act
        var (id, unknownElement) = Run(() =>
        {
            var type = Element.GetType();

            return (Elements.GetElementId(Arguments.ParseArgument($"{ElementIds.First}", GetElementType(type), Document)!), Arguments.ParseArgument($"{UnknownElementId}", GetElementType(type), Document));
        });

        // Assert
        await Assert.That(id).IsEqualTo(ElementIds.First);
        await Assert.That(unknownElement).IsNull();
    }

    [Test]
    [Arguments(true, "W-12")]
    [Arguments(false, null)]
    public async Task RunInTransaction_ChangedParameter_DependsOnResultOfCall(bool isCommitted, string? expectedText)
    {
        // Arrange
        var previousText = Run(ReadMark);

        // Act
        var warnings = Run(() => Transactions.RunInTransaction(Document, "Edit", () => Parameters.TryWrite(Parameters.FindParameter(Element, "Mark")!, "W-12", out _) && isCommitted));

        // Assert
        await Assert.That(warnings).IsEmpty();
        await Assert.That(Run(ReadMark)).IsEqualTo(expectedText ?? previousText);
    }

    [Test]
    public async Task RunInTransaction_FailedCall_RestoresDocument()
    {
        // Act
        var act = () => Run(() => Transactions.RunInTransaction(Document, "Delete", () =>
        {
            Elements.DeleteElements(Document, [ElementIds.First]);

            throw new NotSupportedException();
        }));

        // Assert
        await Assert.That(act).Throws<NotSupportedException>();
        await Assert.That(Run(() => Elements.GetElementId(Element))).IsEqualTo(ElementIds.First);
    }

    [Test]
    public async Task DeleteElements_Element_RemovesOnlyIt()
    {
        // Arrange
        var count = 0;

        // Act
        Run(() => Transactions.RunInTransaction(Document, "Delete", () =>
        {
            count = Elements.DeleteElements(Document, [ElementIds.First]);

            return true;
        }));

        // Assert
        await Assert.That(count).IsGreaterThanOrEqualTo(1);
        await Assert.That(Run(() => Elements.FindElement(Document, ElementIds.First))).IsNull();
        await Assert.That(Run(() => Elements.FindElement(Document, ElementIds.Second))).IsNotNull();
    }

    [Test]
    public async Task CanDelete_ElementOfOpenDocument_ReturnsTrue()
    {
        // Act
        var canDelete = Run(() => Elements.CanDelete(Element));

        // Assert
        await Assert.That(canDelete).IsTrue();
    }

    /// <summary>
    ///     Calls the implementations as Revit does.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="call">The call.</param>
    /// <returns>The result of the call.</returns>
    protected virtual TResult Run<TResult>(Func<TResult> call)
    {
        return call.Invoke();
    }

    /// <summary>
    ///     Closes the document.
    /// </summary>
    protected abstract void Close();

    private string? GetIdentity(object value)
    {
        return Paths.GetIdentity(value, Objects.GetDocument(value));
    }

    private string ReadMark()
    {
        return Parameters.Read(Parameters.FindParameter(Element, "Mark")!, UnitSystem.Metric) switch
        {
            InspectedValue value => value.Text,
            var text => $"{text}"
        };
    }

    private Type GetElementType(Type type)
    {
        while (Arguments.GetArgumentKind(type) is ArgumentKind.Unsupported)
        {
            type = type.BaseType!;
        }

        return type;
    }
}
