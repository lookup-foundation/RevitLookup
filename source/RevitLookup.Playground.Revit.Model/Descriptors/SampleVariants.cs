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

namespace RevitLookup.Playground.Revit.Model.Descriptors;

/// <summary>
///     Creates the values of a member for several arguments.
/// </summary>
internal static class SampleVariants
{
    /// <summary>
    ///     Creates one value for each argument.
    /// </summary>
    /// <typeparam name="TArgument">The type of the argument.</typeparam>
    /// <typeparam name="TResult">The type of the value.</typeparam>
    /// <param name="arguments">The arguments.</param>
    /// <param name="getName">The function that returns the name of an argument.</param>
    /// <param name="read">The function that reads the value for an argument.</param>
    /// <returns>The values with the names of their arguments.</returns>
    public static IVariant Create<TArgument, TResult>(IReadOnlyCollection<TArgument> arguments, Func<TArgument, string> getName, Func<TArgument, TResult> read)
    {
        var variants = Variants.Values<TResult>(arguments.Count);

        foreach (var argument in arguments)
        {
            variants.Add(() => read.Invoke(argument), getName.Invoke(argument));
        }

        return variants;
    }

    /// <summary>
    ///     Creates the values for both ends of a curve or a wall.
    /// </summary>
    /// <typeparam name="TResult">The type of the value.</typeparam>
    /// <param name="read">The function that reads the value for the index of an end.</param>
    /// <returns>The values with the names of the ends.</returns>
    public static IVariant CreateForEnds<TResult>(Func<int, TResult> read)
    {
        return Create([0, 1], static end => end == 0 ? "Start" : "End", read);
    }
}
