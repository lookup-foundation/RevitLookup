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

using System.Globalization;
using Avalonia.Controls;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Appearance;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class WindowBackgroundTests
{
    [Test]
    [Arguments(WindowBackground.Blur)]
    [Arguments(WindowBackground.Acrylic)]
    [Arguments(WindowBackground.Mica)]
    public async Task Background_SystemWithoutEffect_RequestsEffectAndShowsReason(WindowBackground background, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Settings);

        // Act
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { Background = background });
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(window.TransparencyLevelHint).IsEquivalentTo([FindRequestedLevel(background)]);
        await Assert.That(window.FindVisible<TextBlock>().Select(text => text.Text)).Contains($"{background} isn't available on this computer");
    }

    [Test]
    [Arguments(WindowBackground.Solid, "Plain color")]
    [Arguments(WindowBackground.Blur, "Blurred desktop behind the window")]
    [Arguments(WindowBackground.Acrylic, "Translucent, like frosted glass")]
    [Arguments(WindowBackground.Mica, "Light tint of the desktop wallpaper")]
    public async Task ToDescription_DrawnBackground_ReturnsDescription(WindowBackground background, string expectedDescription)
    {
        // Act
        var description = WindowBackgroundConverters.ToDescription.Convert([background, FindRequestedLevel(background)], typeof(string), parameter: null, CultureInfo.InvariantCulture);

        // Assert
        await Assert.That(description).IsEqualTo(expectedDescription);
    }

    [Test]
    public async Task Background_Solid_ShowsDescription(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.Open(Section.Settings);

        // Assert
        await Assert.That(window.FindVisible<TextBlock>().Select(text => text.Text)).Contains("Plain color");
    }

    private static WindowTransparencyLevel FindRequestedLevel(WindowBackground background)
    {
        return background switch
        {
            WindowBackground.Blur => WindowTransparencyLevel.Blur,
            WindowBackground.Acrylic => WindowTransparencyLevel.AcrylicBlur,
            WindowBackground.Mica => WindowTransparencyLevel.Mica,
            _ => WindowTransparencyLevel.None
        };
    }
}
