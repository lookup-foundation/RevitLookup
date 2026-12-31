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

namespace RevitLookup.Desktop.Sections;

/// <summary>
///     Specifies a section of the window, in the order of the section bar.
/// </summary>
internal enum Section
{
    /// <summary>
    ///     The elements of the open documents.
    /// </summary>
    Model,

    /// <summary>
    ///     The objects of the application.
    /// </summary>
    Application,

    /// <summary>
    ///     The identifiers of the Revit API.
    /// </summary>
    Reference,

    /// <summary>
    ///     The loaded assemblies.
    /// </summary>
    Modules,

    /// <summary>
    ///     The entries of the file <c>Revit.ini</c>.
    /// </summary>
    RevitIni,

    /// <summary>
    ///     The settings of RevitLookup.
    /// </summary>
    Settings,

    /// <summary>
    ///     The version, the updates, and the links of RevitLookup.
    /// </summary>
    About
}
