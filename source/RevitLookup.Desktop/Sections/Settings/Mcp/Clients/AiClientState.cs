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

namespace RevitLookup.Desktop.Sections.Settings.Mcp.Clients;

/// <summary>
///     Determines whether an AI client can start the server of RevitLookup.
/// </summary>
internal enum AiClientState
{
    /// <summary>
    ///     The settings have no entry of the server.
    /// </summary>
    NotConfigured,

    /// <summary>
    ///     The settings have an entry that starts the launcher <c>revitlookup</c>, or the program next to the window if no launcher is installed.
    /// </summary>
    Configured,

    /// <summary>
    ///     The settings have an entry with another program or other arguments, for example with the program of one version of Revit.
    /// </summary>
    Outdated
}
