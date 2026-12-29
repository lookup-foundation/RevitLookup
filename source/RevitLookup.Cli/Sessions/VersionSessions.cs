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

using RevitLookup.Contracts.Background;

namespace RevitLookup.Cli.Sessions;

/// <summary>
///     Represents the open Revit processes of one version.
/// </summary>
/// <param name="RevitVersion">The year in the name of the version.</param>
/// <param name="Sessions">The open Revit processes, or an empty list if the background process returned no list.</param>
/// <param name="Failure">The cause of the failed request, or <see langword="null" /> if the background process returned the list or doesn't run.</param>
internal sealed record VersionSessions(string RevitVersion, IReadOnlyList<OpenSession> Sessions, Exception? Failure = null);
