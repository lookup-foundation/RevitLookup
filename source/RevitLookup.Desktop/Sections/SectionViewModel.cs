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

using CommunityToolkit.Mvvm.ComponentModel;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Desktop.Sections;

/// <summary>
///     Represents the state of a section in one window.
/// </summary>
/// <param name="section">The section.</param>
internal abstract class SectionViewModel(Section section) : ObservableObject
{
    /// <summary>
    ///     Gets the section.
    /// </summary>
    public Section Section { get; } = section;

    /// <summary>
    ///     Opens the content of the same section of another window.
    /// </summary>
    /// <param name="source">The section of the window that opens this one.</param>
    public virtual void CopyFrom(SectionViewModel source)
    {
    }

    /// <summary>
    ///     Opens the content that a command of Revit requests.
    /// </summary>
    /// <param name="request">The request. A request without objects opens the last content.</param>
    public virtual void Open(WindowRequest request)
    {
    }

    /// <summary>
    ///     Reads the content again.
    /// </summary>
    public virtual void Refresh()
    {
    }

    /// <summary>
    ///     Cancels the reading of the content.
    /// </summary>
    public virtual void Cancel()
    {
    }
}
