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

using RevitLookup.Cli.Scripts;

namespace RevitLookup.Cli.Tests.Scripts;

internal sealed class ScriptFolderTests
{
    [Test]
    public async Task Create_RejectedFile_ReportsFileAndDeletesFolder(CancellationToken cancellationToken)
    {
        // Arrange
        var folderPath = string.Empty;

        // Act
        var creation = async Task () => await ScriptFolder.CreateAsync(async folder =>
        {
            folderPath = folder.Path;
            await File.WriteAllTextAsync(Path.Combine(folder.Path, "missing", "Script.cs"), string.Empty, cancellationToken);

            return folder;
        });

        // Assert
        await Assert.That(creation).Throws<CommandException>().WithMessageContaining(Path.Combine("missing", "Script.cs"));
        await Assert.That(Directory.Exists(folderPath)).IsFalse();
    }
}
