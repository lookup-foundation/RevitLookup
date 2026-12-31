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

namespace RevitLookup.Playground.Revit.Model;

/// <summary>
///     Creates the generators that vary the sample.
/// </summary>
internal static class SampleRandom
{
    private const int ModulesInMeter = 10;

    [ThreadStatic]
    private static Faker? _faker;

    /// <summary>
    ///     Creates a generator.
    /// </summary>
    /// <param name="stream">The name of the object that the generator varies.</param>
    /// <returns>The generator. The same name gives the same values in every run and on every computer.</returns>
    /// <remarks>The generator contains no texts because the creation of a complete faker takes 300 times longer.</remarks>
    public static Randomizer Create(string stream)
    {
        return new Randomizer(unchecked((int)StableHash.Compute(stream)));
    }

    /// <summary>
    ///     Defines extensions for <see cref="Randomizer" />.
    /// </summary>
    /// <param name="random">The generator.</param>
    extension(Randomizer random)
    {
        /// <summary>
        ///     Selects a size of a building.
        /// </summary>
        /// <param name="minimum">The smallest size in meters.</param>
        /// <param name="maximum">The largest size in meters.</param>
        /// <returns>A multiple of 100 mm, the <see href="https://nvlpubs.nist.gov/nistpubs/Legacy/IR/nbsir79-1791.pdf">building module</see>.</returns>
        public double Length(double minimum, double maximum)
        {
            return (double)random.Int((int)Math.Round(minimum * ModulesInMeter), (int)Math.Round(maximum * ModulesInMeter)) / ModulesInMeter;
        }

        /// <summary>
        ///     Gets the faker that <c>OrNull</c> and <c>OrDefault</c> of Bogus require.
        /// </summary>
        /// <remarks>
        ///     Each thread has one faker, and each read replaces its generator with this one.
        ///     The caller passes the faker directly to a method: the next read on the same thread replaces the generator again.
        /// </remarks>
        public Faker Faker
        {
            get
            {
                var faker = _faker ??= new Faker();
                faker.Random = random;

                return faker;
            }
        }
    }
}
