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

namespace RevitLookup.Cli;

/// <summary>
///     Defines the exit codes of the program.
/// </summary>
internal static class ExitCode
{
    /// <summary>
    ///     The exit code of a command that succeeded.
    /// </summary>
    public const int Success = 0;

    /// <summary>
    ///     The exit code of a command that failed.
    /// </summary>
    public const int Failure = 1;

    /// <summary>
    ///     The exit code of a wrong command line.
    /// </summary>
    public const int InvalidCommandLine = 2;
}
