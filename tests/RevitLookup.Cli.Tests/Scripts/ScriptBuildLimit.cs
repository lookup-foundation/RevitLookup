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

using TUnit.Core.Interfaces;

namespace RevitLookup.Cli.Tests.Scripts;

/// <summary>
///     Limits the number of the tests that compile scripts at the same time.
/// </summary>
/// <remarks>
///     The first compilation reads the .NET SDK from the disk. On a Windows runner with a busy disk, nine compilations at once took 42 seconds. One compilation took 27 seconds.
///     The wait for the limit isn't a part of the time of a test.
/// </remarks>
internal sealed class ScriptBuildLimit : IParallelLimit
{
    /// <inheritdoc />
    public int Limit => 2;
}
