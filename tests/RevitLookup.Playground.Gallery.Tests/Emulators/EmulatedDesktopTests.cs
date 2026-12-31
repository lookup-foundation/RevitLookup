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

using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Desktop;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.CommandLine;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Settings.Mcp.Clients;
using RevitLookup.Desktop.Tests;
using RevitLookup.Playground.Gallery.Emulators;
using RevitLookup.Playground.Revit.Model.Elements;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Gallery.Tests.Emulators;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class EmulatedDesktopTests
{
    [Test]
    public async Task Services_Folders_AreInTemporaryFolder()
    {
        // Arrange
        using var desktop = new EmulatedDesktop(revitVersion: 2027, ModelSize.Empty, NullLoggerFactory.Instance);

        // Act
        string[] paths =
        [
            .. GetPaths(desktop.Services.GetRequiredService<ProductFolders>()),
            .. GetPaths(desktop.Services.GetRequiredService<AiClientFolders>())
        ];

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(desktop.Services.GetRequiredService<TerminalFolders>()).IsNotSameReferenceAs(TerminalFolders.CurrentUser);

            foreach (var path in paths)
            {
                await Assert.That(path).StartsWith(Path.Combine(Path.GetTempPath(), "RevitLookup.Playground.Gallery."));
            }
        }
    }

    [Test]
    public async Task Dispose_ChangedSettings_DeletesTemporaryFolder()
    {
        // Arrange
        var desktop = new EmulatedDesktop(revitVersion: 2027, ModelSize.Empty, NullLoggerFactory.Instance);
        await desktop.ConnectAsync();
        var folder = Directory.GetParent(desktop.Services.GetRequiredService<ProductFolders>().RoamingPath)!;
        desktop.Services.GetRequiredService<SettingsFile<GeneralSettings>>().Update(static settings => settings with { DecimalDigitCount = 2 });
        var files = folder.GetFiles("*.json", SearchOption.AllDirectories);

        // Act
        desktop.Dispose();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(files).IsNotEmpty();
            await Assert.That(Directory.Exists(folder.FullName)).IsFalse();
        }
    }

    private static IEnumerable<string> GetPaths(object folders)
    {
        return folders.GetType()
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(static property => property.PropertyType == typeof(string))
            .Select(property => (string)property.GetValue(folders)!);
    }
}
