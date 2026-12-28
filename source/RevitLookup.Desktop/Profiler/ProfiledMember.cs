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
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Profiler;

/// <summary>
///     Represents the time and the memory of an evaluated member.
/// </summary>
internal sealed record ProfiledMember
{
    /// <summary>
    ///     Gets or initializes the row of the member in the list.
    /// </summary>
    public required MemberRow Row { get; init; }

    /// <summary>
    ///     Gets or initializes the time in milliseconds.
    /// </summary>
    public required double Milliseconds { get; init; }

    /// <summary>
    ///     Gets or initializes the allocated memory in bytes, or <see langword="null" /> if Revit didn't measure it.
    /// </summary>
    public required long? AllocatedBytes { get; init; }

    /// <summary>
    ///     Gets or initializes the part of the time of the slowest member, from 0 to 1.
    /// </summary>
    public required double SlowestFraction { get; init; }

    /// <summary>
    ///     Gets or initializes the part of the total time, from 0 to 1.
    /// </summary>
    public required double TotalFraction { get; init; }

    /// <summary>
    ///     Gets the name of the member.
    /// </summary>
    public string Name => Row.Name;

    /// <summary>
    ///     Gets the text for the part of the total time.
    /// </summary>
    public string PercentText => string.Create(CultureInfo.InvariantCulture, $"{TotalFraction * 100:N1} %");

    /// <summary>
    ///     Gets the text for the time.
    /// </summary>
    public string TimeText => string.Create(CultureInfo.InvariantCulture, $"{Milliseconds:N3} ms");

    /// <summary>
    ///     Gets the text for the allocated memory, or <see langword="null" /> if Revit didn't measure it.
    /// </summary>
    public string? MemoryText => AllocatedBytes switch
    {
        null => null,
        >= 1024 => string.Create(CultureInfo.InvariantCulture, $"{AllocatedBytes / 1024.0:N1} KB"),
        _ => string.Create(CultureInfo.InvariantCulture, $"{AllocatedBytes:N0} B")
    };
}
