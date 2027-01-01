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

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.BottomPanel.Profiler;

/// <summary>
///     Represents a row of the profiler with the time and the memory of an evaluated member.
/// </summary>
/// <remarks>The position in the table is constant, and another member replaces the content after the sorting.</remarks>
internal sealed partial class ProfiledMember : ObservableObject
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ProfiledMember" /> class.
    /// </summary>
    /// <param name="row">The row of the member in the list.</param>
    /// <param name="slowestMilliseconds">The time of the slowest member.</param>
    /// <param name="totalMilliseconds">The time of all members.</param>
    public ProfiledMember(MemberRow row, double slowestMilliseconds, double totalMilliseconds)
    {
        Show(row, slowestMilliseconds, totalMilliseconds);
    }

    /// <summary>
    ///     Gets the row of the member in the list.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Name))]
    public partial MemberRow Row { get; private set; }

    /// <summary>
    ///     Gets the time in milliseconds.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TimeText))]
    public partial double Milliseconds { get; private set; }

    /// <summary>
    ///     Gets the allocated memory in bytes, or <see langword="null" /> if Revit didn't measure it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MemoryText))]
    public partial long? AllocatedBytes { get; private set; }

    /// <summary>
    ///     Gets the part of the time of the slowest member, from 0 to 1.
    /// </summary>
    [ObservableProperty]
    public partial double SlowestFraction { get; private set; }

    /// <summary>
    ///     Gets the part of the total time, from 0 to 1.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PercentText))]
    public partial double TotalFraction { get; private set; }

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
    public string TimeText => PerformanceText.FormatMilliseconds(Milliseconds);

    /// <summary>
    ///     Gets the text for the allocated memory, or <see langword="null" /> if Revit didn't measure it.
    /// </summary>
    public string? MemoryText => AllocatedBytes is { } bytes ? PerformanceText.FormatSize(bytes) : null;

    /// <summary>
    ///     Shows a member at the position of the row.
    /// </summary>
    /// <param name="row">The row of the member in the list.</param>
    /// <param name="slowestMilliseconds">The time of the slowest member.</param>
    /// <param name="totalMilliseconds">The time of all members.</param>
    [MemberNotNull(nameof(Row))]
    public void Show(MemberRow row, double slowestMilliseconds, double totalMilliseconds)
    {
        var milliseconds = row.Member.ComputationMilliseconds ?? 0;

        Row = row;
        Milliseconds = milliseconds;
        AllocatedBytes = row.Member.AllocatedBytes;
        SlowestFraction = slowestMilliseconds > 0 ? milliseconds / slowestMilliseconds : 0;
        TotalFraction = totalMilliseconds > 0 ? milliseconds / totalMilliseconds : 0;
    }
}
