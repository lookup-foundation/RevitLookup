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

using RevitLookup.Contracts.Errors;
using RevitLookup.Desktop.Inspector.Editing;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Tests.Inspector.Editing;

internal sealed class ValueEditorTests
{
    private const string Reason = "\"low\" is not a valid value of \"Base Offset\".";

    private readonly List<string> _writtenTexts = [];

    [Test]
    public async Task Commit_ChangedText_WritesAndCloses()
    {
        // Arrange
        var editor = CreateEditor("100 mm");
        editor.Text = "3000";

        // Act
        await editor.CommitAsync();
        await editor.CommitAsync();

        // Assert
        await Assert.That(_writtenTexts).IsEquivalentTo(["3000"]);
        await Assert.That(editor.IsClosed).IsTrue();
    }

    [Test]
    [Arguments("100 mm")]
    [Arguments(null)]
    public async Task Commit_UnchangedText_ClosesWithoutWriting(string? initialText)
    {
        // Arrange
        var editor = CreateEditor(initialText);

        // Act
        await editor.CommitAsync();

        // Assert
        await Assert.That(_writtenTexts).IsEmpty();
        await Assert.That(editor.IsClosed).IsTrue();
    }

    [Test]
    public async Task Commit_EmptyTextInPlaceOfDifferentValues_WritesEmptyText()
    {
        // Arrange
        var editor = CreateEditor(initialText: null);
        editor.Text = "W";
        editor.Text = string.Empty;

        // Act
        await editor.CommitAsync();

        // Assert
        await Assert.That(_writtenTexts).IsEquivalentTo([string.Empty]);
    }

    [Test]
    public async Task Commit_RejectedText_ShowsReasonUntilNextChange()
    {
        // Arrange
        var editor = CreateEditor("0 mm", new RevitRejectedError { Messages = [Reason] });
        editor.Text = "low";

        // Act
        await editor.CommitAsync();
        var errors = editor.GetErrors(nameof(ValueEditor.Text)).Cast<string>().ToArray();
        editor.Text = "100";

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(errors).IsEquivalentTo([Reason]);
            await Assert.That(editor.HasErrors).IsFalse();
            await Assert.That(editor.IsClosed).IsFalse();
            await Assert.That(editor.IsWriting).IsFalse();
        }
    }

    [Test]
    public async Task Commit_MissingMember_NamesIt()
    {
        // Arrange
        var editor = CreateEditor("0 mm", new NotFoundError { MissingPart = "Parameters[\"Base Offset\"]" });
        editor.Text = "100";

        // Act
        await editor.CommitAsync();

        // Assert
        await Assert.That(editor.Error).IsEqualTo("\"Base Offset\" is not available. Select the object again.");
    }

    [Test]
    public async Task Commit_DeletedObject_ReportsFailureOfObject()
    {
        // Arrange
        var editor = CreateEditor("0 mm", new ObjectDeletedError { ObjectIds = ["o:1"] });
        var failures = new List<Exception>();
        editor.Failed += (_, exception) => failures.Add(exception);
        editor.Text = "100";

        // Act
        await editor.CommitAsync();

        // Assert
        await Assert.That(failures).Count().IsEqualTo(1);
        await Assert.That(editor.IsClosed).IsTrue();
        await Assert.That(editor.HasErrors).IsFalse();
    }

    [Test]
    public async Task Cancel_DuringWriting_CancelsRequest()
    {
        // Arrange
        var requestToken = CancellationToken.None;
        var editor = new ValueEditor((_, cancellationToken) =>
        {
            requestToken = cancellationToken;

            return Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }) { Name = "Mark", InitialText = "1", Options = null, Placeholder = null };

        editor.Text = "2";
        var writing = editor.CommitAsync();

        // Act
        editor.Cancel();
        await writing;

        // Assert
        await Assert.That(requestToken.IsCancellationRequested).IsTrue();
        await Assert.That(editor.IsClosed).IsTrue();
        await Assert.That(editor.HasErrors).IsFalse();
    }

    private ValueEditor CreateEditor(string? initialText, ContractError? error = null)
    {
        return new ValueEditor((text, _) =>
        {
            _writtenTexts.Add(text);

            return error is null ? Task.CompletedTask : Task.FromException(new RemoteInvocationException("The request failed.", errorCode: 0, errorData: null, error));
        }) { Name = "Base Offset", InitialText = initialText, Options = null, Placeholder = null };
    }
}
