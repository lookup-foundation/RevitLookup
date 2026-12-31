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

using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Cli.Tests;

/// <summary>
///     Separates the programs of the tests from the settings and the logs of the playground.
/// </summary>
internal static class TestEnvironment
{
    // The socket of the background process has a path of at most 108 characters on Linux: https://man7.org/linux/man-pages/man7/unix.7.html
    private static readonly ProductFolderOptions ProductFolder = new() { Name = $"RevitLookup.Tests.{Environment.ProcessId}" };

    /// <summary>
    ///     Sets the product folder for this process and the programs that the tests start.
    /// </summary>
    [Before(Assembly)]
    public static void SetProductFolder()
    {
        Environment.SetEnvironmentVariable(ProductFolderOptions.NameVariable, ProductFolder.Name);
    }

    /// <summary>
    ///     Turns off the cleanup of old scripts, which the .NET SDK starts in the background.
    /// </summary>
    /// <remarks>On Windows, the cleanup locks the folder of the script that started it, and a test can't delete this folder.</remarks>
    [Before(Assembly)]
    public static void DisableCleanupOfScripts()
    {
        Environment.SetEnvironmentVariable("DOTNET_CLI_DISABLE_FILE_BASED_APP_ARTIFACTS_AUTOMATIC_CLEANUP", "true");
    }

    /// <summary>
    ///     Deletes the settings and the logs of the tests.
    /// </summary>
    [After(Assembly)]
    public static void DeleteProductFolder()
    {
        string[] paths = [ProductFolder.RoamingDataPath, ProductFolder.LocalDataPath];
        foreach (var path in paths.Where(Directory.Exists))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
