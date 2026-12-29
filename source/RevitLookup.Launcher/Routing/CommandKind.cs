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

namespace RevitLookup.Launcher.Routing;

/// <summary>
///     Determines how the launcher selects the version of Revit.
/// </summary>
internal enum CommandKind
{
    /// <summary>
    ///     Selects the latest installed version, because the command requires no Revit.
    /// </summary>
    Other,

    /// <summary>
    ///     Selects the version of the open Revit. Several open versions are an error.
    /// </summary>
    Model,

    /// <summary>
    ///     Selects the version of the open Revit, and the latest one if several are open.
    /// </summary>
    Server,

    /// <summary>
    ///     Combines the lists of all installed versions.
    /// </summary>
    SessionList
}
