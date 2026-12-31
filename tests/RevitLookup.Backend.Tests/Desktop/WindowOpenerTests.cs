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

using LookupEngine.Descriptors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Backend.Desktop;
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Backend.Tests.Selection;
using RevitLookup.Backend.Tests.Threading;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Desktop;

internal sealed class WindowOpenerTests : IDisposable
{
    private readonly FakeRevitModel _model = new(SystemDescriptors.Default);
    private readonly WindowOpener<SampleDocument> _opener;
    private readonly FakeWindowProcess _process;
    private readonly FakeRevitThread _revitThread = new();
    private readonly FakeRevitSelection _selection = new();
    private readonly ServiceProvider _services;

    public WindowOpenerTests()
    {
        var timeProvider = new FakeTimeProvider();

        _services = new ServiceCollection()
            .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
            .AddSingleton<TimeProvider>(timeProvider)
            .AddSingleton<ISession, FakeSession>()
            .AddSingleton<IRevitThread>(_revitThread)
            .AddSingleton<IRevitModel<SampleDocument>>(_model)
            .AddSingleton<IRevitElements<SampleDocument>>(new FakeRevitElements(_model, timeProvider))
            .AddSingleton<IRevitSelection<SampleDocument>>(_selection)
            .AddSingleton<FakeWindowProcess>()
            .AddSingleton<IWindowProcess>(static provider => provider.GetRequiredService<FakeWindowProcess>())
            .AddBackend<SampleDocument>()
            .BuildServiceProvider();

        _process = _services.GetRequiredService<FakeWindowProcess>();
        _opener = _services.GetRequiredService<WindowOpener<SampleDocument>>();
    }

    public void Dispose()
    {
        _services.Dispose();
    }

    [Test]
    public async Task Open_OpenDocument_RequestsLastContent(CancellationToken cancellationToken)
    {
        // Arrange
        OpenDocument();

        // Act
        await _opener.OpenAsync().WaitAsync(cancellationToken);

        // Assert
        await AssertRequestAsync("d:1");
    }

    [Test]
    public async Task OpenSelection_SelectedElements_RequestsThemInTheirOrder(CancellationToken cancellationToken)
    {
        // Arrange
        var document = OpenDocument();
        _selection.Current = new SelectedReferences<SampleDocument>(document, [301L, 201L]);

        // Act
        await RunAsync(_opener.OpenSelectionAsync(), cancellationToken);

        // Assert
        await AssertRequestAsync("d:1", document.Elements[301], document.Elements[201]);
    }

    [Test]
    public async Task OpenSelection_EmptySelection_RequestsActiveView(CancellationToken cancellationToken)
    {
        // Arrange
        var document = OpenDocument();
        _selection.Current = new SelectedReferences<SampleDocument>(document, []);

        // Act
        await RunAsync(_opener.OpenSelectionAsync(), cancellationToken);

        // Assert
        await AssertRequestAsync("d:1", document.ActiveView!);
    }

    [Test]
    public async Task OpenSelection_DeletedElement_RequestsActiveView(CancellationToken cancellationToken)
    {
        // Arrange
        var document = OpenDocument();
        _selection.Current = new SelectedReferences<SampleDocument>(document, [999L]);

        // Act
        await RunAsync(_opener.OpenSelectionAsync(), cancellationToken);

        // Assert
        await AssertRequestAsync("d:1", document.ActiveView!);
    }

    [Test]
    public async Task OpenActiveView_OpenDocument_RequestsView(CancellationToken cancellationToken)
    {
        // Arrange
        var document = OpenDocument();
        _selection.Current = new SelectedReferences<SampleDocument>(document, [201L]);

        // Act
        await RunAsync(_opener.OpenActiveViewAsync(), cancellationToken);

        // Assert
        await AssertRequestAsync("d:1", document.ActiveView!);
    }

    [Test]
    public async Task OpenDocument_OpenDocument_RequestsDocument(CancellationToken cancellationToken)
    {
        // Arrange
        var document = OpenDocument();

        // Act
        await RunAsync(_opener.OpenDocumentAsync(), cancellationToken);

        // Assert
        await AssertRequestAsync("d:1", document);
    }

    [Test]
    [Arguments(nameof(WindowOpener<>.OpenAsync))]
    [Arguments(nameof(WindowOpener<>.OpenSelectionAsync))]
    [Arguments(nameof(WindowOpener<>.OpenActiveViewAsync))]
    [Arguments(nameof(WindowOpener<>.OpenDocumentAsync))]
    public async Task Open_NoDocument_RequestsLastContent(string methodName, CancellationToken cancellationToken)
    {
        // Act
        await RunAsync(methodName switch
        {
            nameof(WindowOpener<>.OpenSelectionAsync) => _opener.OpenSelectionAsync(),
            nameof(WindowOpener<>.OpenActiveViewAsync) => _opener.OpenActiveViewAsync(),
            nameof(WindowOpener<>.OpenDocumentAsync) => _opener.OpenDocumentAsync(),
            _ => _opener.OpenAsync()
        }, cancellationToken);

        // Assert
        await AssertRequestAsync(documentId: null);
    }

    [Test]
    [Arguments(PickKind.Face)]
    [Arguments(PickKind.Edge)]
    [Arguments(PickKind.Point)]
    [Arguments(PickKind.SubElement)]
    [Arguments(PickKind.LinkedElement)]
    public async Task Pick_PickedObject_RequestsIt(PickKind kind, CancellationToken cancellationToken)
    {
        // Arrange
        var document = OpenDocument();
        _selection.Pick.SetResult(new InspectedSource<SampleDocument>(document.Elements[201], document, "201"));

        // Act
        await RunAsync(_opener.PickAsync(kind), cancellationToken);

        // Assert
        await Assert.That(_selection.PickKind).IsEqualTo(kind);
        await AssertRequestAsync("d:1", document.Elements[201]);
    }

    [Test]
    public async Task Pick_CanceledPick_RequestsNoWindow(CancellationToken cancellationToken)
    {
        // Arrange
        OpenDocument();
        _selection.Pick.SetResult(null);

        // Act
        await RunAsync(_opener.PickAsync(PickKind.Face), cancellationToken);

        // Assert
        await Assert.That(_process.Requests).IsEmpty();
    }

    [Test]
    public async Task Pick_FailedPick_RequestsNoWindow(CancellationToken cancellationToken)
    {
        // Arrange
        _selection.Pick.SetException(new ContractException(new DocumentClosedError()));

        // Act
        await RunAsync(_opener.PickAsync(PickKind.Face), cancellationToken);

        // Assert
        await Assert.That(_process.Requests).IsEmpty();
    }

    [Test]
    public async Task OpenActiveView_RunningWindow_RequestsSameProcessAgain(CancellationToken cancellationToken)
    {
        // Arrange
        var document = OpenDocument();
        await RunAsync(_opener.OpenActiveViewAsync(), cancellationToken);

        // Act
        await RunAsync(_opener.OpenActiveViewAsync(), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_process.StartCount).IsEqualTo(1);
            await Assert.That(_process.Requests).Count().IsEqualTo(2);
            await Assert.That(_process.Requests).All(request => request.IsInFront && request.Values.Single() == document.ActiveView);
        }
    }

    [Test]
    public async Task OpenActiveView_CrashedWindow_OpensViewInNewProcess(CancellationToken cancellationToken)
    {
        // Arrange
        var document = OpenDocument();
        await RunAsync(_opener.OpenDocumentAsync(), cancellationToken);
        _process.Crash();
        _process.Requests.Clear();

        // Act
        await RunAsync(_opener.OpenActiveViewAsync(), cancellationToken);

        // Assert
        await Assert.That(_process.StartCount).IsEqualTo(2);
        await AssertRequestAsync("d:1", document.ActiveView!);
    }

    [Test]
    public async Task OpenActiveView_WindowThatCrashesDuringRequest_CompletesWithoutRequest(CancellationToken cancellationToken)
    {
        // Arrange
        OpenDocument();
        var request = _opener.OpenActiveViewAsync();
        await WaitForPostAsync(cancellationToken);

        // Act
        _process.Crash();
        await RunAsync(request, cancellationToken);

        // Assert
        await Assert.That(_process.Requests).IsEmpty();
    }

    [Test]
    public async Task OpenActiveView_FailedStart_StartsAgainAtNextCommand(CancellationToken cancellationToken)
    {
        // Arrange
        var document = OpenDocument();
        _process.IsFailing = true;
        await RunAsync(_opener.OpenActiveViewAsync(), cancellationToken);
        await Assert.That(_process.Requests).IsEmpty();
        _process.IsFailing = false;

        // Act
        await RunAsync(_opener.OpenActiveViewAsync(), cancellationToken);

        // Assert
        await Assert.That(_process.StartCount).IsEqualTo(2);
        await AssertRequestAsync("d:1", document.ActiveView!);
    }

    [Test]
    public async Task OpenActiveView_ClosedDocument_RequestsLastContent(CancellationToken cancellationToken)
    {
        // Arrange
        var document = OpenDocument();
        var request = _opener.OpenActiveViewAsync();
        await WaitForPostAsync(cancellationToken);

        // Act
        _model.CloseDocument(document);
        await RunAsync(request, cancellationToken);

        // Assert
        await AssertRequestAsync("d:1");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Open_OtherDocumentIsActivatedBeforeRequest_RequestsDocumentOfCommand(bool isPick, CancellationToken cancellationToken)
    {
        // Arrange
        var document = OpenDocument();
        var otherDocument = _model.OpenDocument("d:2");
        var request = isPick ? _opener.PickAsync(PickKind.Face) : _opener.OpenDocumentAsync();

        // Act
        _model.Activate(otherDocument);
        _selection.Pick.SetResult(new InspectedSource<SampleDocument>(document, document, "Document"));
        await RunAsync(request, cancellationToken);

        // Assert
        await AssertRequestAsync("d:1", document);
    }

    private SampleDocument OpenDocument()
    {
        var document = _model.OpenDocument("d:1");
        SampleBuilding.AddTo(document);
        document.ActiveView = document.Add(new SampleView { Id = 501, Name = "Level 1", Category = "Views" });

        return document;
    }

    private async Task RunAsync(Task command, CancellationToken cancellationToken)
    {
        while (!command.IsCompleted)
        {
            _revitThread.RunAll();
            await Task.Delay(TimeSpan.FromMilliseconds(1), cancellationToken);
        }

        await command;
    }

    private async Task WaitForPostAsync(CancellationToken cancellationToken)
    {
        while (!_revitThread.HasPostedAction)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(1), cancellationToken);
        }
    }

    private async Task AssertRequestAsync(string? documentId, params object[] values)
    {
        var (requestedDocumentId, requestedValues, isInFront) = await Assert.That(_process.Requests).HasSingleItem();

        using (Assert.Multiple())
        {
            await Assert.That(requestedDocumentId).IsEqualTo(documentId);
            await Assert.That(requestedValues).IsEquivalentTo(values, CollectionOrdering.Matching);
            await Assert.That(isInFront).IsTrue();
        }
    }
}
