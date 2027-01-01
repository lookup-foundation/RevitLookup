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
using RevitLookup.Desktop.Inspector;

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
    ///     Gets a value indicating whether the section can show the members of an object.
    /// </summary>
    public virtual bool HasInspector => false;

    /// <summary>
    ///     Gets the open objects whose members the section shows, or <see langword="null" /> if it shows no members.
    /// </summary>
    public virtual InspectorViewModel? VisibleInspector => null;

    /// <summary>
    ///     Opens the content of the same section of another window.
    /// </summary>
    /// <param name="source">The section of the window that opens this one.</param>
    public virtual void CopyFrom(SectionViewModel source)
    {
    }

    /// <summary>
    ///     Reads the content of a half again.
    /// </summary>
    /// <param name="part">The half with the focus.</param>
    public virtual void Refresh(SectionPart part)
    {
    }

    /// <summary>
    ///     Attempts to cancel one operation of a half.
    /// </summary>
    /// <param name="part">The half with the focus.</param>
    /// <returns><see langword="true" /> if the section canceled an operation; otherwise, <see langword="false" />.</returns>
    public virtual bool TryCancel(SectionPart part)
    {
        return false;
    }

    /// <summary>
    ///     Finds the documentation of the selected row in a half.
    /// </summary>
    /// <param name="part">The half with the focus.</param>
    /// <returns>The address of the page, or <see langword="null" /> if the documentation has none.</returns>
    public virtual Uri? FindDocumentation(SectionPart part)
    {
        return null;
    }

    /// <summary>
    ///     Reads the missing description of the selected row in a half and finds its documentation.
    /// </summary>
    /// <param name="part">The half with the focus.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the address of the page, or <see langword="null" /> if the documentation has none.
    /// </returns>
    /// <remarks>If the row is described, the method returns a completed task.</remarks>
    public virtual Task<Uri?> FindDocumentationAsync(SectionPart part)
    {
        return Task.FromResult(FindDocumentation(part));
    }

    /// <summary>
    ///     Returns to the previous content of a half.
    /// </summary>
    /// <param name="part">The half with the focus.</param>
    public virtual void GoBack(SectionPart part)
    {
    }

    /// <summary>
    ///     Discards the choices that a person made until the window closes.
    /// </summary>
    /// <remarks>The window of a document only hides when a person closes it, and the sections still exist.</remarks>
    public virtual void OnWindowClosed()
    {
    }
}
