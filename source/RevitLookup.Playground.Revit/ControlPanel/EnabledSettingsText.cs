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

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Creates the text about the delays and the errors that a person switched on.
/// </summary>
internal static class EnabledSettingsText
{
    /// <summary>
    ///     Creates the text for the header of a tab.
    /// </summary>
    /// <param name="delays">The delays, with <see langword="true" /> for each one that is on.</param>
    /// <param name="errors">The errors, with <see langword="true" /> for each one that is on.</param>
    /// <param name="names">The names of the other states, or <see langword="null" /> for a state that is off.</param>
    /// <returns>The text, or <see langword="null" /> if everything is off.</returns>
    public static string? Create(ReadOnlySpan<bool> delays, ReadOnlySpan<bool> errors, params ReadOnlySpan<string?> names)
    {
        string?[] parts = [.. names, CreateCount(delays, "delay"), CreateCount(errors, "error")];
        var visibleParts = parts.OfType<string>().ToArray();

        return visibleParts is [] ? null : $"Switched on: {string.Join(", ", visibleParts)}";
    }

    private static string? CreateCount(ReadOnlySpan<bool> settings, string name)
    {
        return settings.Count(true) switch
        {
            0 => null,
            1 => $"1 {name}",
            var count => string.Create(CultureInfo.InvariantCulture, $"{count} {name}s")
        };
    }
}
