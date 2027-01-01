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

namespace RevitLookup.Cli.Scripts;

/// <summary>
///     Represents the end of a script.
/// </summary>
/// <param name="ExitCode">The exit code of the script.</param>
/// <param name="Messages">The cause of an incomplete output, the exception of the script, and the message about the undone changes.</param>
internal sealed record ScriptResult(int ExitCode, IReadOnlyList<string> Messages);
