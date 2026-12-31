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

using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Playground.Revit.Model.Sessions;

/// <summary>
///     Represents the delays, the themes, and the errors that a developer selects for the emulated Revit.
/// </summary>
internal sealed record EmulatorSettings
{
    /// <summary>
    ///     Gets the time before Revit processes a request.
    /// </summary>
    public TimeSpan Delay { get; init; }

    /// <summary>
    ///     Gets the time that Revit needs to read a member.
    /// </summary>
    public MemberDelay MemberDelay { get; init; } = new();

    /// <summary>
    ///     Gets the theme in the options of Revit.
    /// </summary>
    public ThemeOption ThemeOption { get; init; }

    /// <summary>
    ///     Gets the theme of the operating system.
    /// </summary>
    public RevitTheme SystemTheme { get; init; }

    /// <summary>
    ///     Gets the theme of the user interface.
    /// </summary>
    public RevitTheme Theme => ThemeOption switch
    {
        ThemeOption.Light => RevitTheme.Light,
        ThemeOption.Dark => RevitTheme.Dark,
        _ => SystemTheme
    };

    /// <summary>
    ///     Gets a value indicating whether Revit rolls back each transaction.
    /// </summary>
    public bool ShouldRejectTransactions { get; init; }

    /// <summary>
    ///     Gets a value indicating whether Revit throws an exception when a client opens an element.
    /// </summary>
    public bool ShouldFailReading { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the drawing of each shape in the views fails.
    /// </summary>
    public bool ShouldFailDrawing { get; init; }

    /// <summary>
    ///     Gets a value indicating whether another add-in cancels each save of a person.
    /// </summary>
    public bool ShouldCancelSaves { get; init; }

    /// <summary>
    ///     Gets a value indicating whether Revit can't write the file of each export.
    /// </summary>
    public bool ShouldFailExports { get; init; }
}
