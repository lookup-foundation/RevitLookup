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

using System.Diagnostics;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts;
using RevitLookup.Contracts.Folders;
using RevitLookup.Contracts.Updates;
using RevitLookup.Contracts.Updates.Installation;

namespace RevitLookup.Cli.Updates;

/// <summary>
///     Creates the update service of the background process.
/// </summary>
internal static class BackgroundUpdates
{
    private const string FolderName = "Updates";
    private const string UpdaterFolderName = "Updater";

    /// <summary>
    ///     Creates the service for the installation that contains this program.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <param name="getConnectedProcessIds">The function that returns the identifiers of the connected Revit processes.</param>
    /// <param name="logger">The logger of the failures.</param>
    /// <returns>The service, or <see langword="null" /> if the program is the output of a build.</returns>
    public static UpdateService? Create(string revitVersion, Func<IEnumerable<int>> getConnectedProcessIds, ILogger logger)
    {
        var programFolder = AppContext.BaseDirectory;
        if (InstalledProduct.Find(revitVersion, programFolder) is not { } product)
        {
            return null;
        }

        var folderName = BuildEnvironment.IsProduction ? null : Environment.GetEnvironmentVariable(ProductFolderOptions.NameVariable);
        var productFolder = new ProductFolderOptions { Name = folderName ?? ProductFolderOptions.DefaultName };
        var store = new UpdateStore(Path.Combine(productFolder.LocalDataPath, revitVersion, FolderName), logger);
        var installedUpdaterFolder = Path.GetFullPath(Path.Combine(programFolder, "..", UpdaterFolderName));

        return new UpdateService(
            product,
            store,
            GitHubReleases.Create(),
            new AuthenticodeSignature(Environment.ProcessPath!, logger),
            new RevitProcesses(revitVersion, getConnectedProcessIds),
            new UpdaterLauncher(revitVersion, product.Kind, installedUpdaterFolder, Path.Combine(store.Folder, UpdaterFolderName), Process.Start),
            TimeProvider.System,
            logger);
    }
}
