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

using RevitLookup.Desktop.Inspector.Values;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Values;

internal sealed class PerformanceTextTests
{
    [Test]
    [Arguments(0, "< 100 ns")]
    [Arguments(0.0001, "100 ns")]
    [Arguments(0.00021, "210 ns")]
    [Arguments(0.0482, "48.2 μs")]
    [Arguments(0.9999999, "1 ms")]
    [Arguments(1.24, "1.24 ms")]
    [Arguments(999.99, "999.99 ms")]
    [Arguments(999.9949, "999.99 ms")]
    [Arguments(999.995, "1 s")]
    [Arguments(999.9999, "1 s")]
    [Arguments(1_000, "1 s")]
    [Arguments(2_300, "2.3 s")]
    [Arguments(59_994, "59.99 s")]
    [Arguments(59_999, "1 minute")]
    [Arguments(60_000, "1 minute")]
    [Arguments(90_400, "1 minute, 30 seconds")]
    [Arguments(3_720_000, "1 hour, 2 minutes")]
    public async Task FormatTime_Milliseconds_SelectsUnit(double milliseconds, string text)
    {
        // Act
        var result = PerformanceText.FormatTime(milliseconds);

        // Assert
        await Assert.That(result).IsEqualTo(text);
    }

    [Test]
    [Arguments(0, "< 0.0001 ms")]
    [Arguments(0.0001, "0.0001 ms")]
    [Arguments(0.00021, "0.00021 ms")]
    [Arguments(0.000996, "0.001 ms")]
    [Arguments(0.001, "0.001 ms")]
    [Arguments(21.4, "21.400 ms")]
    [Arguments(2_300, "2,300.000 ms")]
    public async Task FormatMilliseconds_AnyTime_HasSameUnit(double milliseconds, string text)
    {
        // Act
        var result = PerformanceText.FormatMilliseconds(milliseconds);

        // Assert
        await Assert.That(result).IsEqualTo(text);
    }

    [Test]
    [Arguments(0L, "0 B")]
    [Arguments(1L, "1 B")]
    [Arguments(1_023L, "1023 B")]
    [Arguments(1_536L, "1.5 KB")]
    [Arguments(1_572_864L, "1.5 MB")]
    [Arguments(1_610_612_736L, "1.5 GB")]
    public async Task FormatSize_Bytes_SelectsUnit(long bytes, string text)
    {
        // Act
        var result = PerformanceText.FormatSize(bytes);

        // Assert
        await Assert.That(result).IsEqualTo(text);
    }

    [Test]
    [Culture("de-DE")]
    public async Task Format_GermanCulture_UsesInvariantNumbers()
    {
        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(PerformanceText.FormatTime(0.0482)).IsEqualTo("48.2 μs");
            await Assert.That(PerformanceText.FormatTime(90_000)).IsEqualTo("1 minute, 30 seconds");
            await Assert.That(PerformanceText.FormatMilliseconds(1_021.4)).IsEqualTo("1,021.400 ms");
            await Assert.That(PerformanceText.FormatSize(1_536)).IsEqualTo("1.5 KB");
        }
    }
}
