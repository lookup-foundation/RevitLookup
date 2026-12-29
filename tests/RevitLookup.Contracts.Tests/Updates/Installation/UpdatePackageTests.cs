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

using System.Security.Cryptography;
using Bogus;
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.Contracts.Updates.Releases;

namespace RevitLookup.Contracts.Tests.Updates.Installation;

internal sealed class UpdatePackageTests : IDisposable
{
    private readonly byte[] _content = new Randomizer(533).Bytes(250_000);
    private readonly string _folder = Directory.CreateTempSubdirectory("RevitLookup.Tests.").FullName;

    [Test]
    public async Task Download_PublishedContent_ReplacesPreviousFile(CancellationToken cancellationToken)
    {
        // Arrange
        var path = Path.Combine(_folder, "package.msi");
        await File.WriteAllTextAsync(path, "Previous", cancellationToken);
        var sizes = new List<long>();

        // Act
        await UpdatePackage.DownloadAsync(new MemoryStream(_content), CreateFile(_content.Length), path, sizes.Add, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(await UpdatePackage.MatchesAsync(path, CreateFile(_content.Length), cancellationToken)).IsTrue();
            await Assert.That(Directory.GetFiles(_folder)).IsEquivalentTo([path]);
            await Assert.That(sizes).IsInOrder();
            await Assert.That(sizes[^1]).IsEqualTo(_content.Length);
        }
    }

    [Test]
    [Arguments(1)]
    [Arguments(-1)]
    public async Task Download_OtherSize_ThrowsWithoutFile(int sizeDifference, CancellationToken cancellationToken)
    {
        // Arrange
        var path = Path.Combine(_folder, "package.msi");

        // Act
        await Assert.That(async () => await UpdatePackage.DownloadAsync(new MemoryStream(_content), CreateFile(_content.Length + sizeDifference), path, static _ => { }, cancellationToken)).Throws<InvalidDataException>();

        // Assert
        await Assert.That(Directory.GetFiles(_folder)).IsEmpty();
    }

    [Test]
    public async Task Download_OtherChecksum_ThrowsWithoutFile(CancellationToken cancellationToken)
    {
        // Arrange
        var path = Path.Combine(_folder, "package.msi");
        var file = CreateFile(_content.Length);
        _content[^1]++;

        // Act
        await Assert.That(async () => await UpdatePackage.DownloadAsync(new MemoryStream(_content), file, path, static _ => { }, cancellationToken)).Throws<InvalidDataException>();

        // Assert
        await Assert.That(Directory.GetFiles(_folder)).IsEmpty();
    }

    [Test]
    public async Task Matches_MissingOrChangedFile_ReturnsFalse(CancellationToken cancellationToken)
    {
        // Arrange
        var path = Path.Combine(_folder, "package.msi");
        var file = CreateFile(_content.Length);
        var isMissingFileEqual = await UpdatePackage.MatchesAsync(path, file, cancellationToken);
        _content[0]++;
        await File.WriteAllBytesAsync(path, _content, cancellationToken);

        // Act
        var isChangedFileEqual = await UpdatePackage.MatchesAsync(path, file, cancellationToken);

        // Assert
        await Assert.That(isMissingFileEqual).IsFalse();
        await Assert.That(isChangedFileEqual).IsFalse();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Directory.Delete(_folder, recursive: true);
    }

    private PublishedFile CreateFile(long size)
    {
        return new PublishedFile { Name = "package.msi", Size = size, Sha256 = Convert.ToHexStringLower(SHA256.HashData(_content)), DownloadUrl = "https://example.com/package.msi" };
    }
}
