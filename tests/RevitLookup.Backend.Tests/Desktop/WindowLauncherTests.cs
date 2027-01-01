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
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Backend.Tests.Selection;
using RevitLookup.Backend.Tests.Threading;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Testing.Sessions;
using RevitLookup.Testing.Timing;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Desktop;

internal sealed class WindowLauncherTests : IDisposable
{
    private readonly WindowLauncher<SampleDocument> _launcher;
    private readonly FakeRevitModel _model = new();
    private readonly FakeWindowProcess _process;
    private readonly FakeRevitThread _revitThread = new();
    private readonly FakeRevitSelection _selection = new();
    private readonly ServiceProvider _services;

    public WindowLauncherTests()
    {
        var timeProvider = new FakeTimeProvider();

        _services = new ServiceCollection()
            .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
            .AddSingleton<TimeProvider>(timeProvider)
            .AddSingleton<ISession, FakeSession>()
            .AddSingleton<IRevitThread>(_revitThread)
            .AddFakeRevit(_model, new FakeRevitElements(timeProvider), new FakeRevitIdentifiers(timeProvider), SystemDescriptors.Default)
            .AddSingleton<IRevitSelection<SampleDocument>>(_selection)
            .AddSingleton<FakeWindowProcess>()
            .AddSingleton<IWindowProcess>(static provider => provider.GetRequiredService<FakeWindowProcess>())
            .AddBackend<SampleDocument>()
            .BuildServiceProvider();

        _launcher = _services.GetRequiredService<WindowLauncher<SampleDocument>>();
        _process = _services.GetRequiredService<FakeWindowProcess>();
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
        await _launcher.OpenAsync().WaitAsync(cancellationToken);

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
        await RunAsync(_launcher.OpenSelectionAsync(), cancellationToken);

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
        await RunAsync(_launcher.OpenSelectionAsync(), cancellationToken);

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
        await RunAsync(_launcher.OpenSelectionAsync(), cancellationToken);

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
        await RunAsync(_launcher.OpenActiveViewAsync(), cancellationToken);

        // Assert
        await AssertRequestAsync("d:1", document.ActiveView!);
    }

    [Test]
    public async Task OpenDocument_OpenDocument_RequestsDocument(CancellationToken cancellationToken)
    {
        // Arrange
        var document = OpenDocument();

        // Act
        await RunAsync(_launcher.OpenDocumentAsync(), cancellationToken);

        // Assert
        await AssertRequestAsync("d:1", document);
    }

    [Test]
    [Arguments(nameof(WindowLauncher<>.OpenAsync))]
    [Arguments(nameof(WindowLauncher<>.OpenSelectionAsync))]
    [Arguments(nameof(WindowLauncher<>.OpenActiveViewAsync))]
    [Arguments(nameof(WindowLauncher<>.OpenDocumentAsync))]
    public async Task Open_NoDocument_RequestsLastContent(string methodName, CancellationToken cancellationToken)
    {
        // Act
        await RunAsync(methodName switch
        {
            nameof(WindowLauncher<>.OpenSelectionAsync) => _launcher.OpenSelectionAsync(),
            nameof(WindowLauncher<>.OpenActiveViewAsync) => _launcher.OpenActiveViewAsync(),
            nameof(WindowLauncher<>.OpenDocumentAsync) => _launcher.OpenDocumentAsync(),
            _ => _launcher.OpenAsync()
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
        _selection.PickObject = () => new InspectedSource<SampleDocument>(document.Elements[201], document, "201");

        // Act
        await RunAsync(_launcher.PickAsync(kind), cancellationToken);

        // Assert
        await Assert.That(_selection.PickKind).IsEqualTo(kind);
        await AssertRequestAsync("d:1", document.Elements[201]);
    }

    [Test]
    public async Task Pick_CanceledPick_RequestsNoWindow(CancellationToken cancellationToken)
    {
        // Arrange
        OpenDocument();

        // Act
        await RunAsync(_launcher.PickAsync(PickKind.Face), cancellationToken);

        // Assert
        await Assert.That(_process.Requests).IsEmpty();
    }

    [Test]
    public async Task Pick_FailedPick_RequestsNoWindow(CancellationToken cancellationToken)
    {
        // Arrange
        _selection.PickObject = static () => throw new ContractException(new DocumentClosedError());

        // Act
        await RunAsync(_launcher.PickAsync(PickKind.Face), cancellationToken);

        // Assert
        await Assert.That(_process.Requests).IsEmpty();
    }

    [Test]
    public async Task OpenActiveView_RunningWindow_RequestsSameProcessAgain(CancellationToken cancellationToken)
    {
        // Arrange
        var document = OpenDocument();
        await RunAsync(_launcher.OpenActiveViewAsync(), cancellationToken);

        // Act
        await RunAsync(_launcher.OpenActiveViewAsync(), cancellationToken);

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
        await RunAsync(_launcher.OpenDocumentAsync(), cancellationToken);
        _process.Crash();
        _process.Requests.Clear();

        // Act
        await RunAsync(_launcher.OpenActiveViewAsync(), cancellationToken);

        // Assert
        await Assert.That(_process.StartCount).IsEqualTo(2);
        await AssertRequestAsync("d:1", document.ActiveView!);
    }

    [Test]
    public async Task OpenActiveView_WindowThatCrashesDuringRequest_CompletesWithoutRequest(CancellationToken cancellationToken)
    {
        // Arrange
        OpenDocument();
        var request = _launcher.OpenActiveViewAsync();
        await _revitThread.WaitForPostAsync(cancellationToken);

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
        await RunAsync(_launcher.OpenActiveViewAsync(), cancellationToken);
        await Assert.That(_process.Requests).IsEmpty();
        _process.IsFailing = false;

        // Act
        await RunAsync(_launcher.OpenActiveViewAsync(), cancellationToken);

        // Assert
        await Assert.That(_process.StartCount).IsEqualTo(2);
        await AssertRequestAsync("d:1", document.ActiveView!);
    }

    [Test]
    [Arguments(nameof(WindowLauncher<>.OpenSelectionAsync))]
    [Arguments(nameof(WindowLauncher<>.OpenActiveViewAsync))]
    public async Task Open_ClosedDocument_RequestsLastContent(string methodName, CancellationToken cancellationToken)
    {
        // Arrange
        var document = OpenDocument();
        _selection.Change(document, 201);
        var request = methodName is nameof(WindowLauncher<>.OpenSelectionAsync) ? _launcher.OpenSelectionAsync() : _launcher.OpenActiveViewAsync();
        await _revitThread.WaitForPostAsync(cancellationToken);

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
        _selection.PickObject = () => new InspectedSource<SampleDocument>(document, document, "Document");
        var request = isPick ? _launcher.PickAsync(PickKind.Face) : _launcher.OpenDocumentAsync();

        // Act
        _model.Activate(otherDocument);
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
        await Polling.WaitUntilAsync(() =>
        {
            _revitThread.RunAll();

            return command.IsCompleted;
        }, cancellationToken);

        await command;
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
