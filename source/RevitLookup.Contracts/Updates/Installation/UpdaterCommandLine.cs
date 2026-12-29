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

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace RevitLookup.Contracts.Updates.Installation;

/// <summary>
///     Represents the command line with which the background process starts the updater.
/// </summary>
/// <param name="ProcessId">The identifier of the background process, for whose end the updater waits.</param>
/// <param name="RevitVersion">The year in the name of the Revit version.</param>
/// <param name="PackagePath">The full path of the installer.</param>
/// <param name="Sha256">The checksum of the installer.</param>
internal sealed record UpdaterCommandLine(int ProcessId, string RevitVersion, string PackagePath, string Sha256)
{
    /// <summary>
    ///     The file name of the updater.
    /// </summary>
    public const string ExecutableName = "Installer.Updater.exe";

    /// <summary>
    ///     Reads the arguments of the updater.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <param name="commandLine">When this method returns, contains the command line if the arguments are complete.</param>
    /// <returns><see langword="true" /> if the arguments are complete; otherwise, <see langword="false" />.</returns>
    public static bool TryParse(IReadOnlyList<string> arguments, [NotNullWhen(true)] out UpdaterCommandLine? commandLine)
    {
        commandLine = arguments is [var processIdText, { Length: > 0 } revitVersion, var packagePath, { Length: > 0 } sha256]
                      && int.TryParse(processIdText, NumberStyles.None, CultureInfo.InvariantCulture, out var processId)
                      && Path.IsPathFullyQualified(packagePath)
            ? new UpdaterCommandLine(processId, revitVersion, packagePath, sha256)
            : null;

        return commandLine is not null;
    }

    /// <summary>
    ///     Creates the arguments of the updater.
    /// </summary>
    /// <returns>The arguments in the order that <see cref="TryParse" /> reads.</returns>
    public IReadOnlyList<string> ToArguments()
    {
        return [ProcessId.ToString(CultureInfo.InvariantCulture), RevitVersion, PackagePath, Sha256];
    }
}
