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

using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Explorer.Rows;
using RevitLookup.Desktop.Sessions;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.Explorer.Rows;

// The package of the tree uses one buffer for all trees of the process
[NotInParallel("headless")]
internal sealed class ExplorerTreeTests : IDisposable
{
    private const int LevelCount = 250;

    private readonly ExplorerTree _tree = new(new OpenObjects(null!, NullLogger<OpenObjects>.Instance));

    [Test]
    [Arguments(50, 1)]
    [Arguments(50, 60)]
    public async Task Apply_DeletedRows_MovesRowsOfOtherPages(int start, int count)
    {
        // Arrange
        string[] names = [..Enumerable.Range(0, LevelCount).Select(static index => $"Wall {index}")];
        string[] remainingNames = [..names.Take(start), ..names.Skip(start + count)];
        Load(names, skip: 0);
        Load(names, skip: 100);
        var previousRows = _tree.Root.Children.Where(static row => row.IsLoaded).ToDictionary(static row => row.Name!);

        // Act
        Load(remainingNames, skip: 0);

        // Assert
        var rows = _tree.Root.Children;
        using (Assert.Multiple())
        {
            await Assert.That(rows.Select(static row => row.Index)).IsEquivalentTo(Enumerable.Range(0, remainingNames.Length), CollectionOrdering.Matching);
            await Assert.That(rows.Take(200 - count).Select(static row => row.Name!)).IsEquivalentTo(remainingNames.Take(200 - count), CollectionOrdering.Matching).Because("the visible rows of the next page have their content until it loads again");
            await Assert.That(rows.Take(200 - count).Select(row => previousRows[row.Name!])).IsEquivalentTo(rows.Take(200 - count), CollectionOrdering.Matching).Because("a row preserves its children and its place in the selection");
            await Assert.That(rows.Skip(100).Take(100 - count)).All(static row => row.IsOutdated);
        }
    }

    [Test]
    public async Task Apply_ManyReturnedRows_ShowsEachRowOnce()
    {
        // Arrange
        string[] names = [..Enumerable.Range(0, LevelCount).Select(static index => $"Wall {index}")];
        string[] remainingNames = [..names.Skip(150)];
        Load(remainingNames, skip: 0);

        // Act
        Load(names, skip: 100);

        // Assert
        var rows = _tree.Root.Children;
        using (Assert.Multiple())
        {
            await Assert.That(rows).HasDistinctItems();
            await Assert.That(rows.Skip(100).Take(100).Select(static row => row.Name!)).IsEquivalentTo(names.Skip(100).Take(100), CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Apply_OtherSearch_RemovesPreviousRows()
    {
        // Arrange
        Load([..Enumerable.Range(0, 20).Select(static index => $"Category {index}")], skip: 0);
        string[] names = [..Enumerable.Range(0, LevelCount).Select(static index => $"Wall {index}")];

        // Act
        _tree.Apply([new LevelPage(ParentId: null, CreatePage(names, skip: 0))], hasOtherRoots: true);

        // Assert
        await Assert.That(_tree.Root.Children.Where(static row => row.IsLoaded).Select(static row => row.Name!)).IsEquivalentTo(names.Take(ExplorerReader.PageSize), CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(1, 1, "Wall 2")]
    [Arguments(1, 3, "Wall 0")]
    [Arguments(0, 4, "Walls")]
    public async Task FindRow_DeletedRows_ReturnsRowAtSamePlaceOrRowAbove(int start, int count, string expectedName)
    {
        // Arrange
        string[] names = [..Enumerable.Range(0, 4).Select(static index => $"Wall {index}")];
        Load(["Walls", "Windows"], skip: 0);
        var branch = _tree.Root.Children[0];
        _tree.Apply(branch, CreatePage(names, skip: 0));
        _tree.Select([branch.Children[start]]);
        var path = _tree.GetSelectedPath();

        // Act
        _tree.Apply(branch, CreatePage([..names.Take(start), ..names.Skip(start + count)], skip: 0));

        // Assert
        await Assert.That(_tree.SelectedRows).IsEmpty();
        await Assert.That(_tree.FindRow(path)!.Name).IsEqualTo(expectedName);
    }

    [Test]
    public async Task FindRow_DeletedBranch_ReturnsNextBranch()
    {
        // Arrange
        Load(["Doors", "Walls", "Windows"], skip: 0);
        var branch = _tree.Root.Children[1];
        _tree.Apply(branch, CreatePage(["Wall 0"], skip: 0));
        _tree.Select([branch.Children[0]]);
        var path = _tree.GetSelectedPath();

        // Act
        Load(["Doors", "Windows"], skip: 0);

        // Assert
        await Assert.That(_tree.FindRow(path)!.Name).IsEqualTo("Windows");
    }

    [Test]
    public async Task FindRow_EmptyTree_ReturnsNull()
    {
        // Arrange
        Load(["Walls"], skip: 0);
        _tree.Select([_tree.Root.Children[0]]);
        var path = _tree.GetSelectedPath();

        // Act
        Load([], skip: 0);

        // Assert
        await Assert.That(_tree.FindRow(path)).IsNull();
    }

    public void Dispose()
    {
        _tree.Dispose();
    }

    private void Load(string[] names, int skip)
    {
        _tree.Apply(_tree.Root, CreatePage(names, skip));
    }

    private static TreeRows CreatePage(string[] names, int skip)
    {
        return new TreeRows
        {
            Rows = [..names.Skip(skip).Take(ExplorerReader.PageSize).Select(static name => new TreeRow { RowId = name, Name = name, HasChildren = false })],
            Skip = skip,
            TotalCount = names.Length
        };
    }
}
