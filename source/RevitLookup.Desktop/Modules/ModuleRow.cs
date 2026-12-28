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

using System.Collections;
using RevitLookup.Contracts.Tools;

namespace RevitLookup.Desktop.Modules;

/// <summary>
///     Represents a loaded assembly in the table.
/// </summary>
/// <param name="Module">The assembly.</param>
/// <param name="Order">The number of the assembly in the order of loading, which starts at 1.</param>
internal sealed record ModuleRow(LoadedModule Module, int Order)
{
    // The text layout breaks a line at a space of zero width, which has no picture
    private const string BreakOpportunity = "\u200B";

    /// <summary>
    ///     Gets the comparer of the names.
    /// </summary>
    public static IComparer NameComparer { get; } = CreateComparer(static row => row.Module.Name, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Gets the comparer of the versions, which compares each number.
    /// </summary>
    public static IComparer VersionComparer { get; } = CreateComparer(static row => Version.TryParse(row.Module.Version, out var version) ? version : null, Comparer<Version?>.Default);

    /// <summary>
    ///     Gets the comparer of the load contexts.
    /// </summary>
    public static IComparer LoadContextComparer { get; } = CreateComparer(static row => row.Module.LoadContext, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Gets the comparer of the order of loading.
    /// </summary>
    public static IComparer OrderComparer { get; } = CreateComparer(static row => row.Order, Comparer<int>.Default);

    /// <summary>
    ///     Gets the comparer of the paths.
    /// </summary>
    public static IComparer PathComparer { get; } = CreateComparer(static row => row.PathText, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Gets the path, or the origin of an assembly without a file.
    /// </summary>
    public string PathText => Module.Path ?? "Loaded from memory";

    /// <summary>
    ///     Gets the path that wraps after a folder.
    /// </summary>
    public string WrappedPathText => PathText.Replace(@"\", $@"\{BreakOpportunity}", StringComparison.Ordinal);

    /// <summary>
    ///     Gets a value indicating whether the assembly has a file.
    /// </summary>
    public bool HasFile => Module.Path is not null;

    /// <summary>
    ///     Checks whether the name, the version, or the path contains a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true" /> if one of them contains the text; otherwise, <see langword="false" />.</returns>
    public bool Matches(string text)
    {
        return Module.Name.Contains(text, StringComparison.OrdinalIgnoreCase) || Module.Version.Contains(text, StringComparison.OrdinalIgnoreCase) || PathText.Contains(text, StringComparison.OrdinalIgnoreCase);
    }

    private static Comparer<ModuleRow> CreateComparer<TValue>(Func<ModuleRow, TValue> select, IComparer<TValue> comparer)
    {
        return Comparer<ModuleRow>.Create((left, right) => comparer.Compare(select(left), select(right)));
    }
}
