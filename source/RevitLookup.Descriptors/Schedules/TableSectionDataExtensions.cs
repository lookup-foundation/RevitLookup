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

namespace RevitLookup.Descriptors.Schedules;

/// <summary>
///     Contains extension members for <see cref="TableSectionData" />.
/// </summary>
internal static class TableSectionDataExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="TableSectionData" />.
    /// </summary>
    /// <param name="section">The section of a table.</param>
    extension(TableSectionData section)
    {
        /// <summary>
        ///     Returns the numbers of the rows.
        /// </summary>
        /// <returns>The numbers from <see cref="TableSectionData.FirstRowNumber" />.</returns>
        /// <remarks>The first row of a section has the number 0 or 1.</remarks>
        public int[] GetRowNumbers()
        {
            return Enumerable.Range(section.FirstRowNumber, section.NumberOfRows).ToArray();
        }

        /// <summary>
        ///     Returns the numbers of the columns.
        /// </summary>
        /// <returns>The numbers from <see cref="TableSectionData.FirstColumnNumber" />.</returns>
        /// <remarks>The first column of a section has the number 0 or 1.</remarks>
        public int[] GetColumnNumbers()
        {
            return Enumerable.Range(section.FirstColumnNumber, section.NumberOfColumns).ToArray();
        }

        /// <summary>
        ///     Returns the positions of the cells.
        /// </summary>
        /// <returns>The row and the column of each cell, column by column.</returns>
        public (int Row, int Column)[] GetCells()
        {
            var rows = section.GetRowNumbers();
            return section.GetColumnNumbers().SelectMany(_ => rows, static (column, row) => (row, column)).ToArray();
        }
    }
}
