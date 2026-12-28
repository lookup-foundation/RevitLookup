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
using Avalonia.Media;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Appearance;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class WindowBackdropTests
{
    private const string Note = "This system shows a solid background";

    [Test]
    [Arguments(WindowBackground.Blur)]
    [Arguments(WindowBackground.Acrylic)]
    [Arguments(WindowBackground.Mica)]
    public async Task Background_SystemWithoutEffect_ShowsSolidBackgroundAndNote(WindowBackground background, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Settings);

        // Act
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { Background = background });
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(WindowBackdrop.GetIsReplaced(window)).IsTrue();
        await Assert.That(((ISolidColorBrush)window.Background!).Color.A).IsEqualTo(byte.MaxValue);
        await Assert.That(window.FindVisible<TextBlock>().Select(text => text.Text)).Contains(Note);
    }

    [Test]
    public async Task Background_Solid_ShowsNoNote(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.Open(Section.Settings);

        // Assert
        await Assert.That(window.FindVisible<TextBlock>().Select(text => text.Text)).DoesNotContain(Note);
    }
}
