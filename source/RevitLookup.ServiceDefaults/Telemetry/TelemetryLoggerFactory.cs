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

using Microsoft.Extensions.Logging;
#if ENVIRONMENT_PRODUCTION
using Microsoft.Extensions.Logging.Abstractions;
#endif

namespace RevitLookup.ServiceDefaults.Telemetry;

/// <summary>
///     Contains the factory of the loggers for a process without a host.
/// </summary>
public static class TelemetryLoggerFactory
{
    /// <summary>
    ///     Creates the factory whose loggers write only to the dashboard of the playground.
    /// </summary>
    /// <param name="processName">The name of the process, for example <c>cli</c>.</param>
    /// <returns>The factory of the loggers.</returns>
    /// <remarks>The loggers of a release write nothing.</remarks>
    public static ILoggerFactory Create(string processName)
    {
#if ENVIRONMENT_PRODUCTION
        return NullLoggerFactory.Instance;
#else
        return LoggerFactory.Create(builder => builder.AddTelemetry(processName));
#endif
    }
}
