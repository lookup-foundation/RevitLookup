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

using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Backend.Tests.Threading;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Selection;

namespace RevitLookup.Backend.Tests.Selection;

internal sealed class ObjectPickerTests : IDisposable
{
    private readonly CancellationTokenSource _cancellation = new();
    private readonly ObjectPicker<SampleDocument> _picker;
    private readonly FakeRevitThread _revitThread = new();
    private readonly FakeRevitSelection _selection = new();

    public ObjectPickerTests()
    {
        _picker = new ObjectPicker<SampleDocument>(_revitThread, _selection);
    }

    public void Dispose()
    {
        _cancellation.Dispose();
    }

    [Test]
    public async Task Pick_CanceledDuringPick_EndsCommandOfRevit()
    {
        // Arrange
        _selection.PickObject = () =>
        {
            _cancellation.Cancel();

            return null;
        };

        // Act
        var pick = _picker.PickAsync(PickKind.Point, _cancellation.Token);
        _revitThread.RunAll();

        // Assert
        await Assert.That(async () => await pick).Throws<OperationCanceledException>();
        await Assert.That(_revitThread.IsInteractionCanceled).IsTrue();
    }

    [Test]
    public async Task Pick_CanceledBeforeStart_AsksForNoObject()
    {
        // Arrange
        var pick = _picker.PickAsync(PickKind.Face, _cancellation.Token);

        // Act
        await _cancellation.CancelAsync();
        _revitThread.RunAll();

        // Assert
        await Assert.That(async () => await pick).Throws<OperationCanceledException>();
        await Assert.That(_selection.PickKind).IsNull();
    }

    [Test]
    public async Task Pick_ClosedDocument_ThrowsDocumentClosed(CancellationToken cancellationToken)
    {
        // Arrange
        _selection.PickObject = static () => throw new ContractException(new DocumentClosedError());

        // Act
        var pick = _picker.PickAsync(PickKind.Edge, cancellationToken);
        _revitThread.RunAll();
        var exception = await Assert.That(async () => await pick).Throws<ContractException>();

        // Assert
        await Assert.That(exception!.Error).IsTypeOf<DocumentClosedError>();
    }

    [Test]
    public async Task Pick_RefusedByRevit_ThrowsInvalidOperation(CancellationToken cancellationToken)
    {
        // Arrange
        _revitThread.IsRefusing = true;

        // Assert
        await Assert.That(async () => await _picker.PickAsync(PickKind.Face, cancellationToken)).Throws<InvalidOperationException>();
    }
}
