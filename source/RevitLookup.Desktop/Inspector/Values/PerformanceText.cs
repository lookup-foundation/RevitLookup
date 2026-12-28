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
using Humanizer;

namespace RevitLookup.Desktop.Inspector.Values;

/// <summary>
///     Formats the time and the allocated memory of the members.
/// </summary>
internal static class PerformanceText
{
    private const int DigitCount = 2;
    private const int MillisecondsPerSecond = 1000;
    private const int SecondsPerMinute = 60;

    /// <summary>
    ///     Formats a time with the largest unit that results in a number of at least one.
    /// </summary>
    /// <param name="milliseconds">The time in milliseconds.</param>
    /// <returns>The text, for example <c>48.2 μs</c>.</returns>
    /// <remarks>
    ///     A clock of Windows has a <see href="https://learn.microsoft.com/windows/win32/sysinfo/acquiring-high-resolution-time-stamps">resolution of 100 nanoseconds</see>, and it measures zero for a faster member.
    ///     The text has the form of the <see href="https://github.com/microsoft/vstest/blob/main/src/vstest.console/Internal/ConsoleLogger.cs">test platform of Visual Studio</see>, which shows <c>&lt; 1 ms</c>.
    /// </remarks>
    public static string FormatTime(double milliseconds)
    {
        var seconds = milliseconds / MillisecondsPerSecond;
        if (seconds == 0)
        {
            return "< 100 ns";
        }

        if (Math.Round(seconds, DigitCount) is >= SecondsPerMinute and var roundedSeconds)
        {
            return TimeSpan.FromSeconds(roundedSeconds).Humanize(precision: 2, CultureInfo.InvariantCulture);
        }

        // TODO: Remove the condition after the update from Humanizer 3.0.10. ToMetric of the next release accepts a time that rounds up to one second
        if (seconds < 1 && Math.Round(milliseconds, DigitCount) >= MillisecondsPerSecond)
        {
            seconds = 1;
        }

        // The method has no parameter for the culture
        var number = seconds.ToMetric(MetricNumeralFormats.WithSpace, DigitCount).Replace(CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator, CultureInfo.InvariantCulture.NumberFormat.NumberDecimalSeparator);

        return $"{number}s";
    }

    /// <summary>
    ///     Formats a time for a column in which all rows have the same unit.
    /// </summary>
    /// <param name="milliseconds">The time in milliseconds.</param>
    /// <returns>The text with three digits after the point, or with the first two digits of a time below a microsecond.</returns>
    public static string FormatMilliseconds(double milliseconds)
    {
        var number = milliseconds switch
        {
            0 => "< 0.0001",
            < 0.001 => milliseconds.ToString("G2", CultureInfo.InvariantCulture),
            _ => milliseconds.ToString("N3", CultureInfo.InvariantCulture)
        };

        return $"{number} ms";
    }

    /// <summary>
    ///     Formats a size of the memory.
    /// </summary>
    /// <param name="bytes">The number of the bytes.</param>
    /// <returns>The text, for example <c>1.5 KB</c>.</returns>
    public static string FormatSize(long bytes)
    {
        // Humanizer shows zero bytes as bits
        return bytes == 0 ? "0 B" : ByteSize.FromBytes(bytes).ToString(CultureInfo.InvariantCulture);
    }
}
