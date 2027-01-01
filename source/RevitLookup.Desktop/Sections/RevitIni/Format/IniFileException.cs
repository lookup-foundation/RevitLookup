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

namespace RevitLookup.Desktop.Sections.RevitIni.Format;

/// <summary>
///     Represents an error that prevents reading or changing <c>Revit.ini</c>.
/// </summary>
/// <param name="message">The problem and the action that resolves it, for the person at the window.</param>
/// <param name="innerException">The error of the system.</param>
internal sealed class IniFileException(string message, Exception? innerException = null) : Exception(message, innerException);
