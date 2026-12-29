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
///     The exception that is thrown when the program of an installed version doesn't start.
/// </summary>
/// <param name="version">The version.</param>
/// <param name="problem">The problem of the program, a part of a sentence.</param>
internal sealed class ProgramException(InstalledVersion version, string problem) : Exception($"The program of RevitLookup for Revit {version.Name} {problem}. Repair or uninstall it in the installed apps of Windows.");
