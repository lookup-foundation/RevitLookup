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

using LookupFoundation.UI.Avalonia.Icons;

namespace RevitLookup.Desktop.Sections.About;

/// <summary>
///     Represents a page of RevitLookup in the browser.
/// </summary>
/// <param name="Name">The name of the page.</param>
/// <param name="Icon">The icon before the name.</param>
/// <param name="Address">The address of the page.</param>
internal sealed record AboutLink(string Name, Symbol Icon, Uri Address);
