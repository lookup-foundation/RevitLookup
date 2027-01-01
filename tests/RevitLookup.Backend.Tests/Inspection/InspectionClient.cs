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

using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Descriptors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Backend.Inspection.Actions;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Backend.Tests.Selection;
using RevitLookup.Backend.Tests.Threading;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Backend.Tests.Inspection;

/// <summary>
///     Represents a connected client of an inspection with a fake Revit.
/// </summary>
internal sealed class InspectionClient : IDisposable
{
    private readonly IServiceScope _connection;
    private readonly ServiceProvider _services;

    /// <summary>
    ///     Initializes a new instance of the <see cref="InspectionClient" /> class.
    /// </summary>
    /// <param name="descriptors">The descriptors of the sample types, or <see langword="null" /> for the descriptors of the system types.</param>
    public InspectionClient(DescriptorMap? descriptors = null)
    {
        Elements = new FakeRevitElements(TimeProvider);
        Identifiers = new FakeRevitIdentifiers(TimeProvider);

        _services = new ServiceCollection()
            .AddSingleton<TimeProvider>(TimeProvider)
            .AddSingleton<IRevitThread>(RevitThread)
            .AddFakeRevit(Model, Elements, Identifiers, descriptors is null ? SystemDescriptors.Default : DescriptorMap.Combine(SystemDescriptors.Default, descriptors))
            .AddSingleton<IRevitActions<SampleDocument>>(Actions)
            .AddSingleton<IRevitSelection<SampleDocument>>(Selection)
            .AddBackend<SampleDocument>()
            .BuildServiceProvider();

        _connection = _services.CreateScope();
        Document = Model.OpenDocument("d:1");
    }

    /// <summary>
    ///     Gets the thread of the fake Revit.
    /// </summary>
    public FakeRevitThread RevitThread { get; } = new();

    /// <summary>
    ///     Gets the selection in the window of the fake Revit.
    /// </summary>
    public FakeRevitSelection Selection { get; } = new();

    /// <summary>
    ///     Gets the clock.
    /// </summary>
    public FakeTimeProvider TimeProvider { get; } = new();

    /// <summary>
    ///     Gets the model.
    /// </summary>
    public FakeRevitModel Model { get; } = new();

    /// <summary>
    ///     Gets the elements of the documents.
    /// </summary>
    public FakeRevitElements Elements { get; }

    /// <summary>
    ///     Gets the identifiers of the API with their objects.
    /// </summary>
    public FakeRevitIdentifiers Identifiers { get; }

    /// <summary>
    ///     Gets the commands of the objects.
    /// </summary>
    public FakeRevitActions Actions { get; } = new();

    /// <summary>
    ///     Gets the active document.
    /// </summary>
    public SampleDocument Document { get; }

    /// <summary>
    ///     Gets the services of the connection.
    /// </summary>
    public IServiceProvider Services => _connection.ServiceProvider;

    /// <summary>
    ///     Gets the objects that the client opened.
    /// </summary>
    public OpenObjects<SampleDocument> Objects => Services.GetRequiredService<OpenObjects<SampleDocument>>();

    /// <summary>
    ///     Gets the tested inspection.
    /// </summary>
    public IInspection Inspection => Services.GetRequiredService<IInspection>();

    /// <summary>
    ///     Gets the tested changes of the model.
    /// </summary>
    public IEditing Editing => Services.GetRequiredService<IEditing>();

    /// <summary>
    ///     Connects another client to the same Revit.
    /// </summary>
    /// <returns>The services of the connection.</returns>
    public IServiceScope Connect()
    {
        return _services.CreateScope();
    }

    /// <summary>
    ///     Closes the connection of the client.
    /// </summary>
    public void Disconnect()
    {
        _connection.Dispose();
    }

    /// <summary>
    ///     Sends a request and runs the time slices of Revit until the response.
    /// </summary>
    /// <typeparam name="TResult">The type of the response.</typeparam>
    /// <param name="request">The function that sends the request.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the response.
    /// </returns>
    public Task<TResult> SendAsync<TResult>(Func<IInspection, Task<TResult>> request)
    {
        return CompleteAsync(request.Invoke(Inspection));
    }

    /// <summary>
    ///     Runs the time slices of Revit until the response to a request.
    /// </summary>
    /// <typeparam name="TResult">The type of the response.</typeparam>
    /// <param name="response">The task of the request.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the response.
    /// </returns>
    public async Task<TResult> CompleteAsync<TResult>(Task<TResult> response)
    {
        RevitThread.RunAll();

        return await response;
    }

    /// <summary>
    ///     Opens the object at a path.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="documentId">The identifier of the document, or <see langword="null" /> for the active document.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the description of the object.
    /// </returns>
    public Task<InspectedObject> OpenAsync(string path, CancellationToken cancellationToken, string? documentId = null)
    {
        return SendAsync(inspection => inspection.OpenAsync(new OpenObjectRequest { Path = path, DocumentId = documentId }, cancellationToken));
    }

    /// <summary>
    ///     Reads members of an object without a time limit.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="memberPaths">The paths of the members, or <see langword="null" /> for the members of an empty filter.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the members.
    /// </returns>
    public async Task<IReadOnlyList<InspectedMember>> ReadAsync(string objectId, IReadOnlyList<string>? memberPaths, CancellationToken cancellationToken)
    {
        var result = await SendAsync(inspection => inspection.ReadMembersAsync(CreateReadRequest([objectId], memberPaths), cancellationToken));

        return result.Objects[0].Members;
    }

    /// <summary>
    ///     Creates a request for values.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <param name="memberPaths">The paths of the members, or <see langword="null" /> for the members of an empty filter.</param>
    /// <returns>The request without a time limit.</returns>
    public static ReadMembersRequest CreateReadRequest(IReadOnlyList<string> objectIds, IReadOnlyList<string>? memberPaths = null)
    {
        return new ReadMembersRequest
        {
            ObjectIds = objectIds,
            MemberPaths = memberPaths,
            MaxItemCount = 3,
            MaxTextLength = 20,
            TimeLimitMilliseconds = int.MaxValue
        };
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Disconnect();
        _services.Dispose();
    }
}
