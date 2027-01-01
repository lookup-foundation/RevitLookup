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

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RevitLookup.ServiceDefaults;
using StreamJsonRpc;

namespace RevitLookup.Desktop;

/// <summary>
///     Represents the application of the window process.
/// </summary>
/// <remarks>The log contains an unhandled exception of the user interface thread. The application continues after it.</remarks>
internal sealed partial class App : Application
{
    /// <inheritdoc />
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { Args: [var pipeName] } desktop)
        {
            Dispatcher.UIThread.Post(() => _ = RunAsync(desktop, pipeName));
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static async Task RunAsync(IClassicDesktopStyleApplicationLifetime desktop, string pipeName)
    {
        var exitCode = 0;

        try
        {
            var host = DesktopHost.CreateBuilder(pipeName, BuildEnvironment.Name).Build();
            desktop.Exit += (_, _) => host.Dispose();
            LogUnhandledExceptions(host.Services.GetRequiredService<ILogger<App>>());

            await host.StartAsync();
            await host.WaitForShutdownAsync();
        }
        catch (Exception exception) when (exception is ConnectionLostException or OperationCanceledException)
        {
            // Revit closed during the start
        }
        catch (Exception exception)
        {
            await Console.Error.WriteLineAsync(exception.ToString());
            exitCode = 1;
        }

        desktop.Shutdown(exitCode);
    }

    private static void LogUnhandledExceptions(ILogger logger)
    {
        Dispatcher.UIThread.UnhandledException += (_, eventArgs) =>
        {
            LogUnhandledException(logger, eventArgs.Exception);
            eventArgs.Handled = true;
        };
    }

    [LoggerMessage(LogLevel.Critical, "The user interface thread raised an unhandled exception")]
    private static partial void LogUnhandledException(ILogger logger, Exception exception);
}
