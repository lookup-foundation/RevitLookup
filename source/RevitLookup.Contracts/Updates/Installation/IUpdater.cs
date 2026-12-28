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

using System.ComponentModel;

namespace RevitLookup.Contracts.Updates.Installation;

/// <summary>
///     Defines a contract that starts the installation in a separate process.
/// </summary>
internal interface IUpdater
{
    /// <summary>
    ///     Starts the process.
    /// </summary>
    /// <param name="packagePath">The path of the verified installer.</param>
    /// <param name="sha256">The checksum of the installer.</param>
    /// <exception cref="OperationCanceledException">A person declined the administrator rights.</exception>
    /// <exception cref="Win32Exception">The operating system rejected the start.</exception>
    /// <exception cref="IOException">The operating system rejected the copy of the program.</exception>
    /// <remarks>The installation starts after the end of this process.</remarks>
    void Start(string packagePath, string sha256);
}
