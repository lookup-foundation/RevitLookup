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

#if NET
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Backend.Scripts;
using RevitLookup.Backend.Tests.Inspection.Model;

namespace RevitLookup.Backend.Tests.Scripts;

internal sealed class ScriptTransactionScopeTests : IDisposable
{
    private readonly SampleDocument _document;
    private readonly FakeRevitModel _model = new();
    private readonly SampleDocument _otherDocument;
    private readonly ScriptTransactionScope<SampleDocument> _scope;
    private readonly FakeScriptTransactions _transactions;

    public ScriptTransactionScopeTests()
    {
        var elements = new FakeRevitElements(new FakeTimeProvider());

        _document = _model.OpenDocument("d:1");
        _otherDocument = _model.OpenDocument("d:2");
        _transactions = new FakeScriptTransactions(elements) { HasChanges = false };
        _scope = new ScriptTransactionScope<SampleDocument>(_transactions, _model, elements, static _ => { });
    }

    public void Dispose()
    {
        _scope.Dispose();
    }

    [Test]
    public async Task Commit_OneChangedDocument_SavesOnlyIt()
    {
        // Arrange
        _scope.Start("check-walls");
        _transactions.Change(_document);

        // Act
        _scope.Commit();

        // Assert
        await Assert.That(string.Join(",", _transactions.Calls)).IsEqualTo("start d:1,start d:2,assimilate d:1,roll back d:2");
    }

    [Test]
    public async Task Commit_ReadOnlyDocument_SavesOtherDocument()
    {
        // Arrange
        _transactions.ReadOnlyDocuments.Add(_document);
        _scope.Start("check-walls");
        _transactions.Change(_otherDocument);

        // Act
        _scope.Commit();

        // Assert
        await Assert.That(string.Join(",", _transactions.Calls)).IsEqualTo("start d:2,assimilate d:2");
    }

    [Test]
    public async Task Commit_DocumentClosedByScript_SavesOtherDocument()
    {
        // Arrange
        _scope.Start("check-walls");
        _transactions.Change(_otherDocument);
        _model.CloseDocument(_document);

        // Act
        _scope.Commit();

        // Assert
        await Assert.That(string.Join(",", _transactions.Calls)).IsEqualTo("start d:1,start d:2,assimilate d:2");
    }

    [Test]
    public async Task Commit_OpenTransactionInOneDocument_SavesNoDocument()
    {
        // Arrange
        _scope.Start("check-walls");
        _transactions.Change(_document);
        _transactions.OpenTransactions.Add(_otherDocument);

        // Act
        await Assert.That(_scope.Commit).Throws<InvalidOperationException>();

        // Assert
        await Assert.That(string.Join(",", _transactions.Calls)).IsEqualTo("start d:1,start d:2");
    }

    [Test]
    public async Task Commit_OpenTransactionGroup_AdvisesToEndIt()
    {
        // Arrange
        _scope.Start("check-walls");
        _transactions.OpenGroups.Add(_document);

        // Act
        var exception = await Assert.That(_scope.Commit).Throws<InvalidOperationException>();

        // Assert
        await Assert.That(exception!.Message).Contains("Commit the transaction");
    }
}
#endif
