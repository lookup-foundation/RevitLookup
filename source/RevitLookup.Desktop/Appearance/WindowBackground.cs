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
///     Specifies the background behind the islands of a window.
/// </summary>
[JsonConverter(typeof(UnknownFutureValueEnumConverter<WindowBackground>))]
internal enum WindowBackground
{
    /// <summary>
    ///     A background of a later version of RevitLookup, which the windows show as <see cref="Solid" />.
    /// </summary>
    UnknownFutureValue = -1,

    /// <summary>
    ///     One color of the theme.
    /// </summary>
    Solid,

    /// <summary>
    ///     The blurred content behind the window.
    /// </summary>
    Blur,

    /// <summary>
    ///     The blurred content behind the window with a tint and a noise.
    /// </summary>
    Acrylic,

    /// <summary>
    ///     The blurred wallpaper of the desktop.
    /// </summary>
    Mica
}
