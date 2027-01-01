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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Appearance;

namespace RevitLookup.Desktop.Settings;

/// <summary>
///     Represents the settings of the page General.
/// </summary>
internal sealed record GeneralSettings
{
    /// <summary>
    ///     The name of the file with these settings.
    /// </summary>
    public const string FileName = "General.json";

    private const int DefaultStickyLineCount = 5;

    /// <summary>
    ///     Gets or initializes the theme of the windows.
    /// </summary>
    public WindowTheme Theme { get; init; }

    /// <summary>
    ///     Gets or initializes the background behind the islands of a window.
    /// </summary>
    public WindowBackground Background { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the accent color comes from the personalization of Windows.
    /// </summary>
    public bool HasWindowsAccentColor { get; init; } = true;

    /// <summary>
    ///     Gets or initializes a value indicating whether the windows are always in front of the main window of Revit.
    /// </summary>
    public bool IsAboveRevit { get; init; } = true;

    /// <summary>
    ///     Gets or initializes a value indicating whether the window opens with the place and the size of its last use.
    /// </summary>
    public bool IsWindowSizeRemembered { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the parents and the groups of the first visible row remain at the top of the trees and the lists.
    /// </summary>
    public bool HasStickyLines { get; init; } = true;

    /// <summary>
    ///     Gets or initializes the maximum number of parents at the top of a tree.
    /// </summary>
    /// <remarks>The range from 1 to 20 and the default value 5 are the ones of the <see href="https://github.com/JetBrains/intellij-community/blob/master/platform/ide-core-impl/src/com/intellij/openapi/editor/ex/EditorSettingsExternalizable.java">sticky lines of JetBrains</see>. The property returns 5 for a number outside the range.</remarks>
    public int MaxStickyLineCount { get; init => field = value is >= 1 and <= 20 ? value : DefaultStickyLineCount; } = DefaultStickyLineCount;

    /// <summary>
    ///     Gets or initializes a value indicating whether the tab Modify of Revit has the button Inspect Selection.
    /// </summary>
    /// <remarks>The add-in reads the value from the file and changes the tab.</remarks>
    public bool HasModifyTabButton { get; init; }

    /// <summary>
    ///     Gets or initializes the units of the lengths, the areas, the volumes, and the angles.
    /// </summary>
    /// <remarks>The property returns <see cref="QuantityUnitSystem.Project" /> for the name of an unknown system in the file.</remarks>
    public QuantityUnitSystem UnitSystem { get; init => field = value is QuantityUnitSystem.UnknownFutureValue ? QuantityUnitSystem.Project : value; }

    /// <summary>
    ///     Gets or initializes the number of digits after the point, or <see langword="null" /> for all digits.
    /// </summary>
    /// <remarks>A <see cref="double" /> has <see href="https://learn.microsoft.com/dotnet/fundamentals/runtime-libraries/system-double">up to 15 decimal digits of precision</see>. The property returns <see langword="null" /> for a number outside the range from 0 to 15.</remarks>
    public int? DecimalDigitCount { get; init => field = value is >= 0 and <= 15 ? value : null; }
}
