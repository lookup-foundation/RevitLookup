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

namespace RevitLookup.Descriptors;

/// <summary>
///     Contains extension members for <see cref="Variants" />.
/// </summary>
internal static class VariantsExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="Variants" />.
    /// </summary>
    extension(Variants)
    {
        /// <summary>
        ///     Resolves a member for each item of a collection.
        /// </summary>
        /// <typeparam name="TItem">The type of the items.</typeparam>
        /// <typeparam name="TResult">The type of the resolved value.</typeparam>
        /// <param name="items">The arguments of the member.</param>
        /// <param name="describe">A function that returns the name of an item.</param>
        /// <param name="resolve">A function that returns the value of the member for an item.</param>
        /// <returns>The values with the names of their items.</returns>
        /// <remarks>
        ///     If <paramref name="resolve" /> throws an exception for an item, only the variant of the item contains it.
        ///     If several items have the same name, the second and each following name ends with a number, for example <c>Comments (2)</c>.
        /// </remarks>
        public static IVariant ForEach<TItem, TResult>(IReadOnlyCollection<TItem> items, Func<TItem, string> describe, Func<TItem, TResult> resolve)
        {
            var variants = Variants.Values<TResult>(items.Count);
            var names = new HashSet<string>();

            foreach (var item in items)
            {
                variants.Add(() => resolve(item), CreateUniqueName(describe(item), names));
            }

            return variants;
        }

        /// <summary>
        ///     Resolves a member for each value of an enumeration.
        /// </summary>
        /// <typeparam name="TEnum">The type of the enumeration.</typeparam>
        /// <typeparam name="TResult">The type of the resolved value.</typeparam>
        /// <param name="resolve">A function that returns the value of the member for an enumeration value.</param>
        /// <returns>The values with the names of the enumeration values.</returns>
        public static IVariant ForEnum<TEnum, TResult>(Func<TEnum, TResult> resolve) where TEnum : struct, Enum
        {
            return Variants.ForEach(Enum.GetValues<TEnum>(), static value => value.ToString(), resolve);
        }

        /// <summary>
        ///     Resolves a member for each index of objects that have no name.
        /// </summary>
        /// <typeparam name="TResult">The type of the resolved value.</typeparam>
        /// <param name="itemName">The name of one object, for example <c>Layer</c>.</param>
        /// <param name="count">The number of the objects.</param>
        /// <param name="resolve">A function that returns the value of the member for an index from zero.</param>
        /// <returns>The values with the indexes of the objects, for example <c>Layer 0</c>.</returns>
        public static IVariant ForRange<TResult>(string itemName, int count, Func<int, TResult> resolve)
        {
            return Variants.ForEach(Enumerable.Range(0, count).ToArray(), index => $"{itemName} {index}", resolve);
        }

        /// <summary>
        ///     Resolves a member for the start and the end of a curve.
        /// </summary>
        /// <typeparam name="TResult">The type of the resolved value.</typeparam>
        /// <param name="resolve">A function that returns the value of the member for an end. The start is <c>0</c>, and the end is <c>1</c>.</param>
        /// <returns>The values with the names <c>Start</c> and <c>End</c>.</returns>
        public static IVariant ForEnds<TResult>(Func<int, TResult> resolve)
        {
            return Variants.ForEach([0, 1], static end => end == 0 ? "Start" : "End", resolve);
        }

        /// <summary>
        ///     Resolves a member for each phase of a document.
        /// </summary>
        /// <typeparam name="TResult">The type of the resolved value.</typeparam>
        /// <param name="document">The document that contains the phases.</param>
        /// <param name="resolve">A function that returns the value of the member for the ID of a phase.</param>
        /// <returns>The values with the names of the phases.</returns>
        public static IVariant ForPhases<TResult>(Document document, Func<ElementId, TResult> resolve)
        {
            var phases = document.Phases.Cast<Phase>().ToArray();
            return Variants.ForEach(phases, static phase => phase.Name, phase => resolve(phase.Id));
        }

        /// <summary>
        ///     Resolves a member for each category of a document.
        /// </summary>
        /// <typeparam name="TResult">The type of the resolved value.</typeparam>
        /// <param name="document">The document that contains the categories.</param>
        /// <param name="resolve">A function that returns the value of the member for the ID of a category.</param>
        /// <returns>The values with the names of the categories.</returns>
        public static IVariant ForCategories<TResult>(Document document, Func<ElementId, TResult> resolve)
        {
            var categories = document.Settings.Categories.Cast<Category>().ToArray();
            return Variants.ForEach(categories, static category => category.Name, category => resolve(category.Id));
        }

        /// <summary>
        ///     Resolves a member for the active view of a document.
        /// </summary>
        /// <typeparam name="TResult">The type of the resolved value.</typeparam>
        /// <param name="document">The document that contains the view.</param>
        /// <param name="resolve">A function that returns the value of the member for a view.</param>
        /// <returns>The value, or an empty variant if the document has no active view.</returns>
        /// <remarks>A linked document and a document that Revit opened without its interface have no active view.</remarks>
        public static IVariant ForActiveView<TResult>(Document document, Func<View, TResult> resolve)
        {
            var activeView = document.ActiveView;
            return activeView is null ? Variants.Empty<TResult>() : Variants.Value(resolve(activeView), "Active view");
        }
    }

    private static string CreateUniqueName(string name, HashSet<string> names)
    {
        var uniqueName = name;

        for (var number = 2; !names.Add(uniqueName); number++)
        {
            uniqueName = $"{name} ({number})";
        }

        return uniqueName;
    }
}
