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

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Contracts.Serialization;
using StreamJsonRpc;
using StreamJsonRpc.Protocol;

namespace RevitLookup.Ipc.Connections;

/// <summary>
///     Represents one end of a connection that exchanges the messages of the contracts.
/// </summary>
internal sealed class ContractRpc : JsonRpc
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ContractRpc" /> class.
    /// </summary>
    /// <param name="stream">The stream to the other process, which the connection disposes.</param>
    /// <param name="logger">The logger that receives the warnings and the errors of the connection.</param>
    public ContractRpc(Stream stream, ILogger logger) : base(new ContractMessageHandler(stream, CreateFormatter()))
    {
        CancelLocallyInvokedMethodsWhenConnectionIsClosed = true;
        TraceSource = CreateTraceSource(logger);
    }

    /// <summary>
    ///     Waits until the connection ends.
    /// </summary>
    /// <returns>A task that completes when either process closes the connection or the stream fails.</returns>
    public async Task WaitForCloseAsync()
    {
        try
        {
            await Completion.ConfigureAwait(false);
        }
        catch
        {
            // The trace event TraceEvents.Closed contains the exception
        }
    }

    /// <inheritdoc />
    protected override async ValueTask SendAsync(JsonRpcMessage message, CancellationToken cancellationToken)
    {
        try
        {
            await base.SendAsync(message, cancellationToken).ConfigureAwait(false);
        }
        catch when (message is JsonRpcRequest { IsNotification: true })
        {
            // The trace event TraceEvents.TransmissionFailed contains the exception
        }
    }

    /// <inheritdoc />
    protected override Type? GetErrorDetailsDataType(JsonRpcError error)
    {
        return error.Error is { } detail && ContractException.FindErrorType((int)detail.Code) is { } errorType ? errorType : base.GetErrorDetailsDataType(error);
    }

    private static TraceSource CreateTraceSource(ILogger logger)
    {
        var source = new TraceSource(nameof(JsonRpc), SourceLevels.Warning);

        // A new source has the default listener, which writes to the debugger and to the system log of Linux
        source.Listeners.Clear();
        source.Listeners.Add(new LoggerTraceListener(logger));

        return source;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "A source-generated context resolves every type that the formatter serializes.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "A source-generated context resolves every type that the formatter serializes.")]
    private static SystemTextJsonFormatter CreateFormatter()
    {
        var formatter = new SystemTextJsonFormatter
        {
            JsonSerializerOptions = new JsonSerializerOptions(ContractJsonContext.Default.Options)
            {
                TypeInfoResolver = JsonTypeInfoResolver.Combine(ContractJsonContext.Default, IpcJsonContext.Default, new RequestIdTypeInfoResolver())
            }
        };

        formatter.RegisterGenericType<ScriptOutput>();

        return formatter;
    }
}
