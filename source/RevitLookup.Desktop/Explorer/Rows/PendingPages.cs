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
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Explorer.Rows;

/// <summary>
///     Represents pages that Revit returns before the tree shows them.
/// </summary>
/// <param name="reader">The requests of the pages.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <remarks>The instance owns the objects of the pages until the caller takes them.</remarks>
internal sealed class PendingPages(ExplorerReader reader, OpenObjects openObjects) : IDisposable
{
    private readonly List<LevelPage> _pages = [];
    private readonly Dictionary<(string ParentId, int Skip), Task> _readings = [];
    private bool _isDisposed;

    /// <summary>
    ///     Gets the rows of all pages.
    /// </summary>
    public IEnumerable<TreeRow> Rows => _pages.SelectMany(page => page.Rows.Rows);

    /// <summary>
    ///     Gets the rows of the first level, or <see langword="null" /> if the instance has no page of this level.
    /// </summary>
    public IReadOnlyList<TreeRow>? Roots => _pages.Find(page => page.ParentId is null)?.Rows.Rows;

    /// <summary>
    ///     Adds a page.
    /// </summary>
    /// <param name="page">The page. The instance becomes the owner of its objects.</param>
    public void Add(LevelPage page)
    {
        _pages.Add(page);

        if (_isDisposed)
        {
            Dispose();
        }
    }

    /// <summary>
    ///     Reads the page that contains a row. The same page is read once.
    /// </summary>
    /// <param name="parentId">The identifier of the row above the level.</param>
    /// <param name="index">The place of the row among all rows of its level.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous read operation.</returns>
    public Task ReadAsync(string parentId, int index, CancellationToken cancellationToken)
    {
        var skip = ExplorerReader.GetPageStart(index);

        if (!_readings.TryGetValue((parentId, skip), out var reading))
        {
            _readings[(parentId, skip)] = reading = ReadPageAsync(parentId, skip, cancellationToken);
        }

        return reading;
    }

    /// <summary>
    ///     Removes the pages.
    /// </summary>
    /// <returns>The pages. The caller becomes the owner of their objects.</returns>
    public IReadOnlyList<LevelPage> Take()
    {
        LevelPage[] pages = [.._pages];
        _pages.Clear();

        return pages;
    }

    /// <inheritdoc />
    /// <remarks>The instance also releases the objects of a page that Revit returns after the disposal.</remarks>
    public void Dispose()
    {
        _isDisposed = true;
        openObjects.Release(Take().SelectMany(page => page.Rows.Rows).Select(row => row.ObjectId).OfType<string>());
    }

    private async Task ReadPageAsync(string parentId, int skip, CancellationToken cancellationToken)
    {
        Add(new LevelPage(parentId, await reader.ReadChildrenAsync(parentId, skip, cancellationToken)));
    }
}
