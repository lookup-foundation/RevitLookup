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

using RevitLookup.Launcher.Versions;

namespace RevitLookup.Launcher.Programs;

/// <summary>
///     Defines a contract that runs the command line of an installed version.
/// </summary>
internal interface IProgramRunner
{
    /// <summary>
    ///     Runs a command with the standard streams of the launcher.
    /// </summary>
    /// <param name="version">The version that runs the command.</param>
    /// <param name="arguments">The arguments of the command line.</param>
    /// <returns>The exit code of the program.</returns>
    /// <exception cref="ProgramException">The program failed to start.</exception>
    int Run(InstalledVersion version, IReadOnlyList<string> arguments);

    /// <summary>
    ///     Runs a command and reads its standard output.
    /// </summary>
    /// <param name="version">The version that runs the command.</param>
    /// <param name="arguments">The arguments of the command line.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to end the program.</param>
    /// <returns>
    ///     A task that represents the asynchronous command.
    ///     The task result contains the standard output.
    /// </returns>
    /// <exception cref="ProgramException">The program failed to start.</exception>
    Task<string> ReadAsync(InstalledVersion version, IReadOnlyList<string> arguments, CancellationToken cancellationToken);
}
