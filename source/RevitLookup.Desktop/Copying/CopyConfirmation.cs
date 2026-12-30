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

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Icons;

namespace RevitLookup.Desktop.Copying;

/// <summary>
///     Represents the icon of a copy button that becomes a check mark after a copy.
/// </summary>
/// <param name="timeProvider">The clock.</param>
internal sealed partial class CopyConfirmation(TimeProvider timeProvider) : ObservableObject
{
    /// <summary>
    ///     The time between a click and the return of the copy icon.
    /// </summary>
    /// <remarks>The copy button in the gallery of LookupFoundation.UI.Avalonia has the same time: two animations of 333 and 666 milliseconds, one second with the check mark, and 100 milliseconds without an icon.</remarks>
    private static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(333 + 666 + 1000 + 100);

    /// <summary>
    ///     Gets the icon of the button.
    /// </summary>
    [ObservableProperty]
    public partial Symbol Icon { get; private set; } = Symbol.Copy;

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ShowAsync(CancellationToken cancellationToken)
    {
        Icon = Symbol.Checkmark;

        try
        {
            await Task.Delay(Duration, timeProvider, cancellationToken);
            Icon = Symbol.Copy;
        }
        catch (OperationCanceledException)
        {
            // The next copy started the time again
        }
    }
}
