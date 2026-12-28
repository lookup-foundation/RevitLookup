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

using System.Text.Json.Serialization;
using RevitLookup.Contracts.Serialization;

namespace RevitLookup.Desktop.Appearance;

/// <summary>
///     Specifies the theme of the windows.
/// </summary>
[JsonConverter(typeof(UnknownFutureValueEnumConverter<WindowTheme>))]
internal enum WindowTheme
{
    /// <summary>
    ///     A theme of a later version of RevitLookup, which the windows show as <see cref="System" />.
    /// </summary>
    UnknownFutureValue = -1,

    /// <summary>
    ///     The theme of Revit, or the theme of Windows if Revit doesn't have themes.
    /// </summary>
    System,

    /// <summary>
    ///     Dark texts on a light background.
    /// </summary>
    Light,

    /// <summary>
    ///     Light texts on a dark background.
    /// </summary>
    Dark
}
