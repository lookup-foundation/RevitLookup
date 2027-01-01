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

using RevitLookup.Desktop.Sections;

namespace RevitLookup.Desktop.Windows;

/// <summary>
///     Defines a contract that opens the windows.
/// </summary>
internal interface IWindowService
{
    /// <summary>
    ///     Opens a new window with the content of another one.
    /// </summary>
    /// <param name="source">The window with the content.</param>
    void OpenNewWindow(LookupWindowViewModel source);

    /// <summary>
    ///     Opens a new window with a section.
    /// </summary>
    /// <typeparam name="TSection">The type of the section.</typeparam>
    /// <param name="source">The section of the window that opens the new one.</param>
    /// <param name="open">The action that opens the content in the section of the new window.</param>
    void OpenNewWindow<TSection>(TSection source, Action<TSection> open) where TSection : SectionViewModel;
}
