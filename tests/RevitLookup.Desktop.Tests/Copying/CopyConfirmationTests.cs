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

using LookupFoundation.UI.Avalonia.Icons;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Copying;

namespace RevitLookup.Desktop.Tests.Copying;

internal sealed class CopyConfirmationTests
{
    private static readonly TimeSpan TimeOfGallery = TimeSpan.FromMilliseconds(2099);
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(1);

    [Test]
    public async Task Show_TimeOfGallery_ReturnsCopyIcon()
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        var confirmation = new CopyConfirmation(timeProvider);
        var iconBefore = confirmation.Icon;

        // Act
        confirmation.ShowCommand.Execute(null);
        timeProvider.Advance(TimeOfGallery - Moment);
        var (iconAfterCopy, isRunning) = (confirmation.Icon, confirmation.ShowCommand.IsRunning);
        timeProvider.Advance(Moment);
        await confirmation.ShowCommand.ExecutionTask!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(iconBefore).IsEqualTo(Symbol.Copy);
            await Assert.That(iconAfterCopy).IsEqualTo(Symbol.Checkmark);
            await Assert.That(isRunning).IsTrue();
            await Assert.That(confirmation.Icon).IsEqualTo(Symbol.Copy);
        }
    }

    [Test]
    public async Task Show_SecondCopy_StartsTimeAgain()
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        var confirmation = new CopyConfirmation(timeProvider);
        confirmation.ShowCommand.Execute(null);
        var firstCopy = confirmation.ShowCommand.ExecutionTask!;
        timeProvider.Advance(TimeOfGallery - Moment);

        // Act
        confirmation.ShowCommand.Execute(null);
        await firstCopy;
        timeProvider.Advance(TimeOfGallery - Moment);
        var (iconAfterSecondCopy, isRunning) = (confirmation.Icon, confirmation.ShowCommand.IsRunning);
        timeProvider.Advance(Moment);
        await confirmation.ShowCommand.ExecutionTask!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(iconAfterSecondCopy).IsEqualTo(Symbol.Checkmark);
            await Assert.That(isRunning).IsTrue();
            await Assert.That(confirmation.Icon).IsEqualTo(Symbol.Copy);
        }
    }
}
