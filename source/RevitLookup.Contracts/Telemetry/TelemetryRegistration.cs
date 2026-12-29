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
#if !ENVIRONMENT_PRODUCTION
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;
#endif

namespace RevitLookup.Contracts.Telemetry;

/// <summary>
///     Contains extension members for <see cref="ILoggingBuilder" /> to send the log to the dashboard of the playground.
/// </summary>
public static class TelemetryRegistration
{
    private const string EndpointVariable = "OTEL_EXPORTER_OTLP_ENDPOINT";
    private const string ServiceNameVariable = "OTEL_SERVICE_NAME";

    /// <summary>
    ///     Defines extensions for <see cref="ILoggingBuilder" />.
    /// </summary>
    /// <param name="builder">The <see cref="ILoggingBuilder" /> to add the exporter to.</param>
    extension(ILoggingBuilder builder)
    {
        /// <summary>
        ///     Adds the OpenTelemetry exporter of the log to the specified <see cref="ILoggingBuilder" />.
        /// </summary>
        /// <param name="processName">The name of a process that the add-in starts, for example <c>desktop</c>, or <see langword="null" /> for the process of the add-in.</param>
        /// <returns>The <see cref="ILoggingBuilder" /> for chaining.</returns>
        /// <remarks>
        ///     A development build adds the exporter if its environment contains the address of the dashboard and the name of the resource.
        ///     A release contains no exporter.
        /// </remarks>
        public ILoggingBuilder AddTelemetry(string? processName = null)
        {
#if !ENVIRONMENT_PRODUCTION
            if (Environment.GetEnvironmentVariable(EndpointVariable) is not { Length: > 0 } || Environment.GetEnvironmentVariable(ServiceNameVariable) is not { Length: > 0 } resourceName)
            {
                return builder;
            }

            // The process inherits the name of the resource from the add-in. The dashboard separates the logs only by this name.
            var serviceName = processName is null ? resourceName : $"{resourceName}-{processName}";

            builder.AddOpenTelemetry(options =>
            {
                options.IncludeFormattedMessage = true;
                options.SetResourceBuilder(ResourceBuilder.CreateDefault().AddService(serviceName, autoGenerateServiceInstanceId: false));
                options.AddOtlpExporter();
            });
#endif

            return builder;
        }
    }
}
