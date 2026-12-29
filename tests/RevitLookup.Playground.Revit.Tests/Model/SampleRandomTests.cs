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

using Bogus;
using RevitLookup.Playground.Revit.Model;

namespace RevitLookup.Playground.Revit.Tests.Model;

internal sealed class SampleRandomTests
{
    private const string Key = "Walls/0/Comments";
    private const int ValueCount = 1000;

    [Test]
    public async Task Create_SameKey_ReturnsSameNumbers()
    {
        // Assert
        await Assert.That(CreateNumbers().SequenceEqual(CreateNumbers())).IsTrue();

        static int[] CreateNumbers()
        {
            var random = SampleRandom.Create(Key);

            return [.. Enumerable.Range(0, ValueCount).Select(_ => random.Int())];
        }
    }

    [Test]
    public async Task Faker_OrNull_UsesNumbersOfGenerator()
    {
        // Arrange
        var random = SampleRandom.Create(Key);
        var sameRandom = SampleRandom.Create(Key);

        // Act
        var values = Enumerable.Range(0, ValueCount).Select(_ => "text".OrNull(random.Faker, 0.3f)).ToArray();
        var expectedValues = Enumerable.Range(0, ValueCount).Select(_ => "text".OrNull(new Faker { Random = sameRandom }, 0.3f)).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(values.SequenceEqual(expectedValues)).IsTrue();
            await Assert.That(values.Count(static value => value is null)).IsBetween(250, 350);
        }
    }

    [Test]
    public async Task Faker_SeveralThreads_ReturnsValuesOfOneThread()
    {
        // Arrange
        var expectedValues = Enumerable.Range(0, ValueCount).Select(Create).ToArray();

        // Act
        var values = new string?[ValueCount];
        Parallel.For(0, ValueCount, index => values[index] = Create(index));

        // Assert
        await Assert.That(values.SequenceEqual(expectedValues)).IsTrue();

        static string? Create(int index)
        {
            var random = SampleRandom.Create($"{Key}/{index}");

            return $"{random.Int()}".OrNull(random.Faker, 0.5f);
        }
    }
}
