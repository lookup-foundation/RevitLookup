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

using RevitLookup.Backend.Inspection;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Defines the tests that each implementation of <see cref="IRevitModel{TDocument}" /> passes.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
internal abstract class RevitModelContract<TDocument> where TDocument : class
{
    private const string UnknownDocumentId = "d:999";
    private const long UnknownElementId = 999_999_999;

    /// <summary>
    ///     Gets the tested model.
    /// </summary>
    protected abstract IRevitModel<TDocument> Model { get; }

    /// <summary>
    ///     Gets an open document.
    /// </summary>
    protected abstract TDocument Document { get; }

    /// <summary>
    ///     Gets the IDs of two elements in the document.
    /// </summary>
    /// <remarks>The first element has a parameter with the name <c>Mark</c>.</remarks>
    protected abstract (long First, long Second) ElementIds { get; }

    private object Element => Model.FindElement(Document, ElementIds.First)!;

    [Test]
    public async Task FindDocument_Identifier_ReturnsOnlyOpenDocument()
    {
        // Act
        var (id, foundId, unknownDocument) = Run(() =>
        {
            var documentId = Model.GetDocumentId(Document);

            return (documentId, Model.GetDocumentId(Model.FindDocument(documentId)!), Model.FindDocument(UnknownDocumentId));
        });

        // Assert
        await Assert.That(foundId).IsEqualTo(id);
        await Assert.That(unknownDocument).IsNull();
    }

    [Test]
    public async Task CloseDocument_OpenDocument_RaisesEvent()
    {
        // Arrange
        var document = Document;
        var id = Run(() => Model.GetDocumentId(document));
        var closedCount = 0;
        Model.DocumentClosed += (_, _) => closedCount++;

        // Act
        Close();

        // Assert
        await Assert.That(closedCount).IsEqualTo(1);
        await Assert.That(Run(() => Model.IsOpen(document))).IsFalse();
        await Assert.That(Run(() => Model.FindDocument(id))).IsNull();
    }

    [Test]
    public async Task FindElement_Id_ReturnsOnlyExistingElement()
    {
        // Act
        var (id, documentId, unknownElement) = Run(() => (Model.GetElementId(Element), Model.GetDocumentId(Model.GetDocument(Element)!), Model.FindElement(Document, UnknownElementId)));

        // Assert
        await Assert.That(id).IsEqualTo(ElementIds.First);
        await Assert.That(documentId).IsEqualTo(Run(() => Model.GetDocumentId(Document)));
        await Assert.That(unknownElement).IsNull();
    }

    [Test]
    public async Task GetPathStart_DocumentAndElement_SelectsSameObject()
    {
        // Act
        var (identities, foundIdentities) = Run(() =>
        {
            object[] objects = [Document, Element];

            return (objects.Select(GetIdentity).ToArray(), objects.Select(value => GetIdentity(Model.FindPathStart(Model.GetPathStart(value)!, Document)!)).ToArray());
        });

        // Assert
        await Assert.That(foundIdentities).IsEquivalentTo(identities);
        await Assert.That(Run(() => Model.FindPathStart("Missing", Document))).IsNull();
    }

    [Test]
    public async Task GetIdentity_SameAndAnotherElement_DistinguishesThem()
    {
        // Act
        var (first, again, second) = Run(() => (GetIdentity(Element), GetIdentity(Element), GetIdentity(Model.FindElement(Document, ElementIds.Second)!)));

        // Assert
        await Assert.That(again).IsNotNull().And.IsEqualTo(first);
        await Assert.That(second).IsNotEqualTo(first);
    }

    [Test]
    public async Task FindParameter_KeyOfEachParameter_ReturnsItsParameter()
    {
        // Act
        var (parameters, foundParameters) = Run(() =>
        {
            var declarations = Model.GetParameters(Element).Select(parameter => Model.DescribeParameter(parameter, Element)).ToArray();

            return (declarations, declarations.Select(declaration => Model.DescribeParameter(Model.FindParameter(Element, declaration.BuiltInParameter ?? declaration.Guid?.ToString() ?? declaration.Name)!, Element)).ToArray());
        });

        // Assert
        await Assert.That(parameters).IsNotEmpty().And.All(static parameter => parameter is { Kind: MemberKind.Parameter, State: MemberState.Pending, Value: null });
        await Assert.That(foundParameters).IsEquivalentTo(parameters);
        await Assert.That(Run(() => Model.FindParameter(Element, "Missing"))).IsNull();
    }

    [Test]
    public async Task ParseArgument_IdOfElement_ReturnsElement()
    {
        // Act
        var (id, unknownElement) = Run(() =>
        {
            var type = Element.GetType();

            return (Model.GetElementId(Model.ParseArgument($"{ElementIds.First}", GetElementType(type), Document)!), Model.ParseArgument($"{UnknownElementId}", GetElementType(type), Document));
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
        var warnings = Run(() => Model.RunInTransaction(Document, "Edit", () => Model.TryWriteParameter(Model.FindParameter(Element, "Mark")!, "W-12", out _) && isCommitted));

        // Assert
        await Assert.That(warnings).IsEmpty();
        await Assert.That(Run(ReadMark)).IsEqualTo(expectedText ?? previousText);
    }

    [Test]
    public async Task RunInTransaction_FailedCall_RestoresDocument()
    {
        // Act
        var act = () => Run(() => Model.RunInTransaction(Document, "Delete", () =>
        {
            Model.DeleteElements(Document, [ElementIds.First]);

            throw new NotSupportedException();
        }));

        // Assert
        await Assert.That(act).Throws<NotSupportedException>();
        await Assert.That(Run(() => Model.GetElementId(Element))).IsEqualTo(ElementIds.First);
    }

    [Test]
    public async Task DeleteElements_Element_RemovesOnlyIt()
    {
        // Arrange
        var count = 0;

        // Act
        Run(() => Model.RunInTransaction(Document, "Delete", () =>
        {
            count = Model.DeleteElements(Document, [ElementIds.First]);

            return true;
        }));

        // Assert
        await Assert.That(count).IsGreaterThanOrEqualTo(1);
        await Assert.That(Run(() => Model.FindElement(Document, ElementIds.First))).IsNull();
        await Assert.That(Run(() => Model.FindElement(Document, ElementIds.Second))).IsNotNull();
    }

    [Test]
    public async Task GetActions_Element_ContainsDeletion()
    {
        // Act
        var actions = Run(() => Model.GetActions(Element, Document));

        // Assert
        await Assert.That(actions).Contains(static action => action is { Id: "delete", CanExecute: true, ChangesModel: true });
    }

    /// <summary>
    ///     Calls the model as Revit does.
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
        return Model.GetIdentity(value, Model.GetDocument(value));
    }

    private string ReadMark()
    {
        return Model.ReadParameter(Model.FindParameter(Element, "Mark")!, UnitSystem.Metric) switch
        {
            InspectedValue value => value.Text,
            var text => $"{text}"
        };
    }

    private Type GetElementType(Type type)
    {
        while (Model.GetArgumentKind(type) is ArgumentKind.Unsupported)
        {
            type = type.BaseType!;
        }

        return type;
    }
}
