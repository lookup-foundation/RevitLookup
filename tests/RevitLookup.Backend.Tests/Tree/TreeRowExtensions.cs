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

using RevitLookup.Contracts.Tree;

namespace RevitLookup.Backend.Tests.Tree;

/// <summary>
///     Provides extension methods for the rows of a tree.
/// </summary>
internal static class TreeRowExtensions
{
    /// <summary>
    ///     Defines extensions for a list of rows.
    /// </summary>
    /// <param name="rows">The rows.</param>
    extension(IEnumerable<TreeRow> rows)
    {
        /// <summary>
        ///     Returns the texts that a person sees in the rows.
        /// </summary>
        /// <returns>The name of each row with its right text after a vertical bar, for example <c>Walls | 4</c>.</returns>
        public List<string> GetTexts()
        {
            return [..rows.Select(static row => row.Description is null ? row.Name : $"{row.Name} | {row.Description}")];
        }
    }
}
