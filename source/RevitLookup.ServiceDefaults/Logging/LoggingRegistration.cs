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

#if NET11_0_OR_GREATER
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.ServiceDefaults.Logging;

/// <summary>
///     Contains extension members for <see cref="IHostApplicationBuilder" /> to add the log of the process.
/// </summary>
public static class LoggingRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IHostApplicationBuilder" />.
    /// </summary>
    /// <typeparam name="TBuilder">The type of the builder.</typeparam>
    /// <param name="builder">The <see cref="IHostApplicationBuilder" /> to add the services to.</param>
    extension<TBuilder>(TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Adds the log files with the records from the level Information to the specified <see cref="IHostApplicationBuilder" />.
        /// </summary>
        /// <param name="fileNamePrefix">The start of the name of each file, for example <c>Desktop</c>.</param>
        /// <returns>The <see cref="IHostApplicationBuilder" /> for chaining.</returns>
        public TBuilder AddFileLogging(string fileNamePrefix)
        {
            builder.Services.TryAddSingleton(TimeProvider.System);
            builder.Services.AddSingleton<ILoggerProvider>(provider => new FileLoggerProvider(fileNamePrefix, provider.GetRequiredService<IOptions<ProductFolderOptions>>().Value, provider.GetRequiredService<TimeProvider>()));
            builder.Services.AddHostedService<UnhandledExceptionLogger>();

            builder.Logging.SetMinimumLevel(LogLevel.Information);

            return builder;
        }
    }
}
#endif
