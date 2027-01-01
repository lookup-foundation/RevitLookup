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

using Avalonia;
using Avalonia.Controls;

namespace RevitLookup.Desktop.Sections.Workspace;

/// <summary>
///     Represents the view of a section with a tree and a list of members.
/// </summary>
internal sealed partial class WorkspaceView : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="WorkspaceView" /> class.
    /// </summary>
    public WorkspaceView()
    {
        InitializeComponent();
        Layout.SearchBox = InspectorTools.SearchBox;
    }

    /// <summary>
    ///     Gets or sets the name of the section above the tree.
    /// </summary>
    [GeneratedStyledProperty]
    public partial string? Header { get; set; }
}
