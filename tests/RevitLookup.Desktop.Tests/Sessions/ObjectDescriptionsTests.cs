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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Testing.Threading;
using RevitLookup.Testing.Timing;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sessions;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ObjectDescriptionsTests
{
    [Test]
    public async Task ReadAsync_TwoCallsOfOneTurn_SendsOneRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var descriptions = desktop.GetService<ObjectDescriptions>();
        var wall = await OpenAsync(desktop, cancellationToken);
        var previousCount = desktop.Requests!.Count("inspection/describe");

        // Act
        var results = await Task.WhenAll(descriptions.ReadAsync([wall.ObjectId], cancellationToken), descriptions.ReadAsync([wall.ObjectId], cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(results.Select(objects => objects.Single().Name)).IsEquivalentTo([wall.Name, wall.Name]);
            await Assert.That(desktop.Requests.Count("inspection/describe") - previousCount).IsEqualTo(1);
        }
    }

    [Test]
    public async Task ReadAsync_CallAfterResponse_SendsAnotherRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var descriptions = desktop.GetService<ObjectDescriptions>();
        var wall = await OpenAsync(desktop, cancellationToken);
        var previousCount = desktop.Requests!.Count("inspection/describe");

        // Act
        await descriptions.ReadAsync([wall.ObjectId], cancellationToken);

        // A fast response continues the test in the turn of the first call
        await Task.Yield();
        await descriptions.ReadAsync([wall.ObjectId], cancellationToken);

        // Assert
        await Assert.That(desktop.Requests.Count("inspection/describe") - previousCount).IsEqualTo(2);
    }

    [Test]
    public async Task ReadAsync_FirstCallIsCanceled_ReturnsObjectsToSecondCall(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var descriptions = desktop.GetService<ObjectDescriptions>();
        var wall = await OpenAsync(desktop, cancellationToken);
        using var cancellation = new CancellationTokenSource();
        desktop.Addin.Revit.IsDialogOpen = true;
        var canceledReading = descriptions.ReadAsync([wall.ObjectId], cancellation.Token);
        var reading = descriptions.ReadAsync([wall.ObjectId], cancellationToken);

        // Act
        cancellation.Cancel();
        desktop.Addin.Revit.IsDialogOpen = false;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((await reading).Single().Name).IsEqualTo(wall.Name);
            await Assert.That(async () => await canceledReading).Throws<OperationCanceledException>();
        }
    }

    [Test]
    public async Task ReadAsync_EachCallIsCanceled_CancelsRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var descriptions = desktop.GetService<ObjectDescriptions>();
        var wall = await OpenAsync(desktop, cancellationToken);
        var previousCount = desktop.Requests!.Count("$/cancelRequest");
        using var cancellation = new CancellationTokenSource();
        desktop.Addin.Revit.IsDialogOpen = true;
        var readings = new[] { descriptions.ReadAsync([wall.ObjectId], cancellation.Token), descriptions.ReadAsync([wall.ObjectId], cancellation.Token) };

        // Act
        cancellation.Cancel();
        await Polling.WaitUntilAsync(() => readings.All(reading => reading.IsCanceled), cancellationToken);

        // Assert
        await Polling.WaitUntilAsync(() => desktop.Requests.Count("$/cancelRequest") > previousCount, cancellationToken);
    }

    [Test]
    public async Task ReadAsync_RejectionAfterCancellation_LeavesNoUnobservedException(CancellationToken cancellationToken)
    {
        // Arrange
        const string message = "The wall is deleted after the cancellation.";
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var generalSettings = desktop.GetService<SettingsFile<GeneralSettings>>();
        var isCanceled = false;

        // Act
        var exceptions = await UnobservedExceptions.CollectAsync(message, async () =>
        {
            var inspection = new FakeInspection();
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var reading = new ObjectDescriptions(inspection, generalSettings).ReadAsync(["o:1"], cancellation.Token);
            cancellation.Cancel();
            await Assert.That(async () => await reading).Throws<OperationCanceledException>();
            isCanceled = inspection.IsCanceled;
            inspection.Response.SetException(new InvalidOperationException(message));

            return new WeakReference(inspection.Response.Task);
        }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isCanceled).IsTrue();
            await Assert.That(exceptions).IsEmpty();
        }
    }

    private static Task<InspectedObject> OpenAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        return desktop.GetService<ObjectReader>().OpenAsync($"{desktop.Walls[0].Id}", documentId: null, cancellationToken);
    }

    /// <summary>
    ///     Represents an add-in that only describes objects.
    /// </summary>
    private sealed class FakeInspection : IInspection
    {
        /// <summary>
        ///     Gets the response that the test completes.
        /// </summary>
        public TaskCompletionSource<DescribeObjectsResult> Response { get; } = new();

        /// <summary>
        ///     Gets a value indicating whether the window canceled the request.
        /// </summary>
        public bool IsCanceled { get; private set; }

        /// <inheritdoc />
        public Task<DescribeObjectsResult> DescribeAsync(DescribeObjectsRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.Register(() => IsCanceled = true);

            return Response.Task;
        }

        /// <inheritdoc />
        public Task<InspectedObject> OpenAsync(OpenObjectRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task<GetItemsResult> GetItemsAsync(GetItemsRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task<InspectedMembers> GetMembersAsync(GetMembersRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task<ReadMembersResult> ReadMembersAsync(ReadMembersRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task<InspectedMember> EvaluateAsync(EvaluateMemberRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task<ObjectPreview> GetPreviewAsync(GetPreviewRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task<ConvertNumberResult> ConvertAsync(ConvertNumberRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task<RunActionResult> RunActionAsync(RunActionRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task ReleaseAsync(ReleaseObjectsRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }
}
