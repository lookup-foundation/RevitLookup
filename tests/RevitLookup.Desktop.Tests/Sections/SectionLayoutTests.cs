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

using Avalonia.Controls;
using Avalonia.Input;
using RevitLookup.Desktop.Sections;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sections;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SectionLayoutTests
{
    [Test]
    public async Task IsRightPaneVisible_WidthChanges_HasChoiceForEachWidth(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 800);
        var isVisibleInWideWindow = window.Layout.IsRightPaneVisible;

        // Act
        window.Resize(width: 900, height: 800);
        var isVisibleInNarrowWindow = window.Layout.IsRightPaneVisible;
        window.Press(PhysicalKey.F4);
        window.Resize(width: 1200, height: 800);
        window.Press(PhysicalKey.F4);
        var isVisibleAfterKey = window.Layout.IsRightPaneVisible;
        window.Resize(width: 900, height: 800);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isVisibleInWideWindow).IsTrue();
            await Assert.That(isVisibleInNarrowWindow).IsFalse();
            await Assert.That(isVisibleAfterKey).IsFalse();
            await Assert.That(window.Layout.IsRightPaneVisible).IsTrue();
        }
    }

    [Test]
    public async Task IsRightPaneVisible_HiddenBeforeRestart_IsHiddenInEachSection(CancellationToken cancellationToken)
    {
        // Arrange
        string settings;
        using (var desktop = await ConnectedDesktop.StartAsync(cancellationToken))
        {
            var window = await desktop.RequestWindowAsync(cancellationToken);
            window.Resize(width: 1200, height: 800);
            window.Press(PhysicalKey.F4);
            settings = await File.ReadAllTextAsync(GetSettingsPath(desktop), cancellationToken);
        }

        // Act
        using var restartedDesktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(GetSettingsPath(desktop))!);
            File.WriteAllText(GetSettingsPath(desktop), settings);
        });

        var restartedWindow = await restartedDesktop.RequestWindowAsync(cancellationToken);
        restartedWindow.Resize(width: 1200, height: 800);
        restartedWindow.Open(Section.Model);
        var isVisibleInModel = restartedWindow.Layout.IsRightPaneVisible;
        restartedWindow.Open(Section.Application);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isVisibleInModel).IsFalse();
            await Assert.That(restartedWindow.Layout.IsRightPaneVisible).IsFalse();
        }
    }

    [Test]
    public async Task IsRightPaneVisible_ChoiceInNarrowWindow_DoesNotChangeSettings(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 900, height: 800);

        // Act
        window.Press(PhysicalKey.F4);
        window.Press(PhysicalKey.F4);

        // Assert
        await Assert.That(File.Exists(GetSettingsPath(desktop))).IsFalse();
        window.Resize(width: 1200, height: 800);
        await Assert.That(window.Layout.IsRightPaneVisible).IsTrue();
    }

    [Test]
    public async Task FocusSearch_ControlAndF_FocusesSearchOfSection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var searchBox = new TextBox();
        window.Layout.Tools = searchBox;
        window.Layout.SearchBox = searchBox;
        ConnectedDesktop.RunJobs();

        // Act
        window.Press(PhysicalKey.F, RawInputModifiers.Control);

        // Assert
        await Assert.That(searchBox.IsFocused).IsTrue();
    }

    private static string GetSettingsPath(ConnectedDesktop desktop)
    {
        return Path.Combine(desktop.Folders.RoamingDataPath, "2027", "Settings", "Details.json");
    }
}
