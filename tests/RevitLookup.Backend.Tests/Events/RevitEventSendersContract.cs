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

using RevitLookup.Backend.Events;

namespace RevitLookup.Backend.Tests.Events;

/// <summary>
///     Defines the tests that each implementation of <see cref="IRevitEventSenders" /> passes.
/// </summary>
internal abstract class RevitEventSendersContract : RevitContract
{
    /// <summary>
    ///     Gets the tested senders with one open document.
    /// </summary>
    protected abstract IRevitEventSenders Senders { get; }

    /// <summary>
    ///     Gets the open document.
    /// </summary>
    protected abstract object Document { get; }

    [Test]
    public async Task Events_OpenDocument_HaveSenderAndDistinctNames()
    {
        // Act
        var senders = Senders.Current;

        // Assert
        await Assert.That(Senders.Events.Select(static revitEvent => revitEvent.Name)).IsNotEmpty().And.HasDistinctItems();
        await Assert.That(Senders.Events).All(revitEvent => senders.Any(revitEvent.SenderType.IsInstanceOfType));
    }

    [Test]
    public async Task Changed_ClosedDocument_IsAbsentInSenders()
    {
        // Arrange
        var document = Document;
        var sendersBefore = Senders.Current;
        var sendersInEvent = new List<IReadOnlyList<object>>();
        Senders.Changed += (_, _) => sendersInEvent.Add(Senders.Current);

        // Act
        Close();

        // Assert
        await Assert.That(sendersBefore).Contains(document);
        await Assert.That(sendersInEvent[^1]).DoesNotContain(document);
    }

    /// <summary>
    ///     Closes <see cref="Document" />.
    /// </summary>
    protected abstract void Close();
}
