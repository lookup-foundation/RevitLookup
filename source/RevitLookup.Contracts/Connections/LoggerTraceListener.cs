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
using System.Globalization;
using System.Reflection;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Errors;
using StreamJsonRpc;

namespace RevitLookup.Contracts.Connections;

/// <summary>
///     Writes the trace events of a connection to a logger.
/// </summary>
/// <param name="logger">The logger that receives the events.</param>
internal sealed partial class LoggerTraceListener(ILogger logger) : TraceListener
{
    /// <inheritdoc />
    public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? message)
    {
        if (message is null)
        {
            return;
        }

        LogTraceEvent(logger, GetLevel(eventType, id), message);
    }

    /// <inheritdoc />
    public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? format, params object?[]? args)
    {
        if ((JsonRpc.TraceEvents)id is JsonRpc.TraceEvents.LocalInvocationError && args is [_, var method, Exception exception] && Unwrap(exception) is ContractException rejection)
        {
            LogRejection(logger, method, rejection.Message);
            return;
        }

        var message = args is null || format is null ? format : string.Format(CultureInfo.InvariantCulture, format, args);
        TraceEvent(eventCache, source, eventType, id, message);
    }

    /// <inheritdoc />
    public override void Write(string? message)
    {
    }

    /// <inheritdoc />
    public override void WriteLine(string? message)
    {
    }

    private static LogLevel GetLevel(TraceEventType eventType, int id)
    {
        return ((JsonRpc.TraceEvents)id, eventType) switch
        {
            // The response contains the type, the message, and the call stack of every exception
            (JsonRpc.TraceEvents.ExceptionNotSerializable, _) => LogLevel.Trace,
            // A process that crashes breaks the connection, and this process continues its work
            (JsonRpc.TraceEvents.Closed, _) => LogLevel.Warning,
            (_, TraceEventType.Critical) => LogLevel.Critical,
            (_, TraceEventType.Error) => LogLevel.Error,
            _ => LogLevel.Warning
        };
    }

    private static Exception Unwrap(Exception exception)
    {
        return exception switch
        {
            AggregateException { InnerExceptions: [var inner] } => Unwrap(inner),
            TargetInvocationException { InnerException: { } inner } => Unwrap(inner),
            _ => exception
        };
    }

    [LoggerMessage("{Message}")]
    private static partial void LogTraceEvent(ILogger logger, LogLevel level, string message);

    [LoggerMessage(LogLevel.Information, "The request {Method} is rejected: {Reason}")]
    private static partial void LogRejection(ILogger logger, object? method, string reason);
}
