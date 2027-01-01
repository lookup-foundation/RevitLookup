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

namespace RevitLookup.Desktop.Explorer.Rows;

/// <summary>
///     Represents a page of a level with the place of the level in the tree.
/// </summary>
/// <param name="ParentId">The identifier of the row above the level, or <see langword="null" /> for the first level.</param>
/// <param name="Rows">The rows.</param>
internal sealed record LevelPage(string? ParentId, TreeRows Rows);
