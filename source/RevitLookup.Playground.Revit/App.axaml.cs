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
using RevitLookup.Playground.Revit.ControlPanel;

namespace RevitLookup.Playground.Revit;

/// <summary>
///     Represents the application with the control panel.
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
            var logger = EmulatorHost.GetService<ILogger<App>>();
            Dispatcher.UIThread.UnhandledException += (_, eventArgs) =>
            {
                LogUnhandledException(logger, eventArgs.Exception);
                eventArgs.Handled = true;
            };

            var lifetime = EmulatorHost.GetService<IHostApplicationLifetime>();
            lifetime.ApplicationStopping.Register(() => Dispatcher.UIThread.Post(() => desktop.Shutdown()));

            desktop.MainWindow = EmulatorHost.GetService<ControlPanelWindow>();
        }

        base.OnFrameworkInitializationCompleted();
    }

    [LoggerMessage(LogLevel.Critical, "The user interface thread raised an unhandled exception")]
    private static partial void LogUnhandledException(ILogger logger, Exception exception);
}
