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
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RevitLookup.Desktop.About.Updates;
using RevitLookup.Desktop.Events;
using RevitLookup.Desktop.Windows;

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
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var logger = DesktopHost.GetService<ILogger<App>>();
            Dispatcher.UIThread.UnhandledException += (_, eventArgs) =>
            {
                LogUnhandledException(logger, eventArgs.Exception);
                eventArgs.Handled = true;
            };

            var lifetime = DesktopHost.GetService<IHostApplicationLifetime>();
            lifetime.ApplicationStopping.Register(() => Dispatcher.UIThread.Post(() => desktop.Shutdown()));

            Dispatcher.UIThread.Post(() => _ = RunWindowsAsync(desktop, logger, lifetime.ApplicationStopping));
        }

        base.OnFrameworkInitializationCompleted();
    }

    // The next command in Revit starts another process
    private static async Task RunWindowsAsync(IClassicDesktopStyleApplicationLifetime desktop, ILogger logger, CancellationToken cancellationToken)
    {
        try
        {
            await Task.WhenAll(DesktopHost.GetService<EventRecorder>().RunAsync(cancellationToken), DesktopHost.GetService<UpdateMonitor>().RunAsync(cancellationToken), DesktopHost.GetService<WindowService>().RunAsync(cancellationToken));
        }
        catch (Exception exception)
        {
            LogWindowsFailed(logger, exception);
            desktop.Shutdown(exitCode: 1);
        }
    }

    [LoggerMessage(LogLevel.Critical, "The user interface thread raised an unhandled exception")]
    private static partial void LogUnhandledException(ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Critical, "Main window could not be opened")]
    private static partial void LogWindowsFailed(ILogger logger, Exception exception);
}
